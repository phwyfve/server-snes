using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Zenject;

public class MenuWorkflow : MonoBehaviour, IWorkflow 
{
    [SerializeField]
    GameObject MainView;

    [Inject]
    LoadGameWorkflow loadGameWorkflow;

    IWorkflow nextWorkflow = null;

    public void WorkflowEnable() { MainView.SetActive(true); nextWorkflow = null; }
    public void WorkflowDisable() { MainView.SetActive(false); nextWorkflow = null; }
    public IWorkflow WorkflowUpdate() { return nextWorkflow; }

    public void OnClickStart()
    {
        nextWorkflow = loadGameWorkflow;
    }

    public void OnClickExit()
    {
#if UNITY_EDITOR
         UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
