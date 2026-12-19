// FractalEditorUtil.cs
// Editor helpers for the Fractal Traversal kit.
// UdonSharp and VRChat SDK editor APIs change between versions. This file
// reaches them by reflection, so the kit compiles with any recent version.
// If a call is not found, the helper logs a clear message and continues.

using System;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;

namespace FractalTraversal.EditorTools
{
    public static class FractalEditorUtil
    {
        public const string Root = "Assets/FractalTraversal";
        public const string Generated = Root + "/Generated";
        public const string MaterialFolder = Generated + "/Materials";

        public static Type FindType(string fullName)
        {
            foreach (Assembly a in AppDomain.CurrentDomain.GetAssemblies())
            {
                Type t = a.GetType(fullName, false);
                if (t != null) return t;
            }
            return null;
        }

        public static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = System.IO.Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, System.IO.Path.GetFileName(path));
        }

        // ---------- UdonSharp ----------

        public static Type UdonSharpBehaviourType => FindType("UdonSharp.UdonSharpBehaviour");
        public static Type ProgramAssetType => FindType("UdonSharp.UdonSharpProgramAsset");

        /// Makes an UdonSharpProgramAsset for every UdonSharp script in the kit.
        /// Returns the number of assets it made.
        public static int EnsureProgramAssets()
        {
            Type usb = UdonSharpBehaviourType;
            Type pa = ProgramAssetType;
            if (usb == null || pa == null)
            {
                Debug.LogError("[FractalTraversal] UdonSharp is not installed. Add the VRChat Worlds SDK (it includes UdonSharp) with the VRChat Creator Companion.");
                return -1;
            }
            FieldInfo srcField = pa.GetField("sourceCsScript", BindingFlags.Public | BindingFlags.Instance);
            if (srcField == null)
            {
                Debug.LogError("[FractalTraversal] UdonSharpProgramAsset.sourceCsScript not found. Create the program assets by hand: select each script in Assets/FractalTraversal/Scripts and use Create > U# Script program asset.");
                return -1;
            }

            var existing = AssetDatabase.FindAssets("t:" + pa.Name)
                .Select(g => AssetDatabase.LoadAssetAtPath(AssetDatabase.GUIDToAssetPath(g), pa))
                .Where(o => o != null)
                .Select(o => srcField.GetValue(o) as MonoScript)
                .Where(s => s != null)
                .ToList();

            int made = 0;
            foreach (string guid in AssetDatabase.FindAssets("t:MonoScript", new[] { Root + "/Scripts" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                MonoScript script = AssetDatabase.LoadAssetAtPath<MonoScript>(path);
                if (script == null) continue;
                Type cls = script.GetClass();
                if (cls == null || !usb.IsAssignableFrom(cls)) continue;
                if (existing.Contains(script)) continue;
                ScriptableObject asset = ScriptableObject.CreateInstance(pa);
                srcField.SetValue(asset, script);
                AssetDatabase.CreateAsset(asset, System.IO.Path.ChangeExtension(path, ".asset"));
                made++;
            }
            if (made > 0)
            {
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();
                MethodInfo compileAll = pa.GetMethods(BindingFlags.Public | BindingFlags.Static)
                    .FirstOrDefault(m => m.Name == "CompileAllCsPrograms");
                if (compileAll != null)
                {
                    try { compileAll.Invoke(null, DefaultArgs(compileAll, 0)); }
                    catch (Exception e) { Debug.LogWarning("[FractalTraversal] UdonSharp compile call failed: " + e.Message); }
                }
            }
            return made;
        }

        /// Adds an UdonSharpBehaviour so that UdonSharp also makes its backing UdonBehaviour.
        public static T AddUdonSharp<T>(GameObject go) where T : Component
        {
            Type undo = FindType("UdonSharpEditor.UdonSharpUndo");
            if (undo != null)
            {
                MethodInfo generic = undo.GetMethods(BindingFlags.Public | BindingFlags.Static)
                    .FirstOrDefault(m => m.Name == "AddComponent" && m.IsGenericMethodDefinition && m.GetParameters().Length == 1);
                if (generic != null)
                {
                    try { return (T)generic.MakeGenericMethod(typeof(T)).Invoke(null, new object[] { go }); }
                    catch (Exception e) { Debug.LogWarning("[FractalTraversal] UdonSharpUndo.AddComponent failed, trying the next way: " + e.Message); }
                }
            }
            Type ext = FindType("UdonSharpEditor.UdonSharpComponentExtensions");
            if (ext != null)
            {
                MethodInfo add = ext.GetMethods(BindingFlags.Public | BindingFlags.Static)
                    .FirstOrDefault(m => m.Name == "AddUdonSharpComponent" && m.IsGenericMethodDefinition && m.GetParameters().Length == 1);
                if (add != null)
                {
                    try { return (T)add.MakeGenericMethod(typeof(T)).Invoke(null, new object[] { go }); }
                    catch (Exception e) { Debug.LogWarning("[FractalTraversal] AddUdonSharpComponent failed, using AddComponent: " + e.Message); }
                }
            }
            T c = go.AddComponent<T>();
            InvokeIfFound("UdonSharpEditor.UdonSharpEditorUtility", "RunBehaviourSetup", c);
            return c;
        }

        /// Copies the values you set on an UdonSharp proxy into its UdonBehaviour.
        public static void SyncProxy(Component behaviour)
        {
            if (behaviour == null) return;
            if (!InvokeIfFound("UdonSharpEditor.UdonSharpEditorUtility", "CopyProxyToUdon", behaviour))
                InvokeIfFound("UdonSharpEditor.UdonSharpComponentExtensions", "ApplyProxyModifications", behaviour);
            EditorUtility.SetDirty(behaviour);
        }

        public static Component GetBackingUdon(Component behaviour)
        {
            Type util = FindType("UdonSharpEditor.UdonSharpEditorUtility");
            MethodInfo m = util?.GetMethods(BindingFlags.Public | BindingFlags.Static)
                .FirstOrDefault(x => x.Name == "GetBackingUdonBehaviour" && x.GetParameters().Length >= 1);
            if (m != null)
            {
                try { return m.Invoke(null, DefaultArgs(m, 1, behaviour)) as Component; }
                catch (Exception) { }
            }
            Type ub = FindType("VRC.Udon.UdonBehaviour");
            return ub != null ? behaviour.GetComponent(ub) : null;
        }

        public static bool InvokeIfFound(string typeName, string method, object firstArg)
        {
            Type t = FindType(typeName);
            if (t == null) return false;
            foreach (MethodInfo m in t.GetMethods(BindingFlags.Public | BindingFlags.Static).Where(x => x.Name == method))
            {
                ParameterInfo[] ps = m.GetParameters();
                if (ps.Length < 1 || !ps[0].ParameterType.IsInstanceOfType(firstArg)) continue;
                if (ps.Skip(1).Any(p => !p.HasDefaultValue)) continue;
                try { m.Invoke(null, DefaultArgs(m, 1, firstArg)); return true; }
                catch (Exception e) { Debug.LogWarning("[FractalTraversal] " + typeName + "." + method + " failed: " + e.Message); }
            }
            return false;
        }

        static object[] DefaultArgs(MethodInfo m, int given, params object[] first)
        {
            ParameterInfo[] ps = m.GetParameters();
            object[] args = new object[ps.Length];
            for (int i = 0; i < ps.Length; i++)
            {
                if (i < given && i < first.Length) args[i] = first[i];
                else args[i] = ps[i].HasDefaultValue ? ps[i].DefaultValue : (ps[i].ParameterType.IsValueType ? Activator.CreateInstance(ps[i].ParameterType) : null);
            }
            return args;
        }

        // ---------- Components by name (VRChat SDK) ----------

        public static Component AddComponentByName(GameObject go, string fullName)
        {
            Type t = FindType(fullName);
            if (t == null)
            {
                Debug.LogWarning("[FractalTraversal] Component type not found: " + fullName + ". Add it by hand (see the setup guide).");
                return null;
            }
            return go.GetComponent(t) ?? go.AddComponent(t);
        }

        public static bool SetMember(object target, string name, object value)
        {
            if (target == null) return false;
            Type t = target.GetType();
            const BindingFlags F = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;
            FieldInfo f = t.GetField(name, F);
            if (f != null) { f.SetValue(target, value); return true; }
            PropertyInfo p = t.GetProperty(name, F);
            if (p != null && p.CanWrite) { p.SetValue(target, value); return true; }
            return false;
        }

        /// Sets every flag of an enum field (for example "all MIDI events").
        public static bool SetAllEnumFlags(object target, string name)
        {
            if (target == null) return false;
            FieldInfo f = target.GetType().GetField(name, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
            if (f == null || !f.FieldType.IsEnum) return false;
            long all = 0;
            foreach (object v in Enum.GetValues(f.FieldType)) all |= Convert.ToInt64(v);
            f.SetValue(target, Enum.ToObject(f.FieldType, all));
            return true;
        }
    }
}
