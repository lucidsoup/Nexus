// LabBoard.cs (UdonSharp)
// The lab's big board: shows the last reaction and its equation.
// Local only (each flask and burner tells it what happened, on every client).

using TMPro;
using UdonSharp;
using UnityEngine;

[UdonBehaviourSyncMode(BehaviourSyncMode.None)]
public class LabBoard : UdonSharpBehaviour
{
    public TextMeshPro title;
    public TextMeshPro body;

    public void Show(string head, string text)
    {
        if (title != null) title.text = head;
        if (body != null) body.text = text;
    }
}
