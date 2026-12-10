using UnityEngine;

// Main menu "Start" button (wired by Ruby Ammaser > Set Up Game Features): opens level select.
public class menubuttons : MonoBehaviour
{
    public void OpenLevelSelect() => SceneFlow.Load("LevelSelect");
}
