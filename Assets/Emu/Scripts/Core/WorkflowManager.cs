using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Zenject;

public class WorkflowManager : MonoBehaviour
{

    private IWorkflow currentWorkflow;

    protected IWorkflow CurrentWorkflow { get { return currentWorkflow; } set { currentWorkflow = value; } }

    protected void StartWorkflow(IWorkflow nextWorkflow) 
    {
        if(currentWorkflow != null) {
            Debug.Log($"changeWorkflow from {currentWorkflow.GetType().Name} to {nextWorkflow.GetType().Name}");
            currentWorkflow.WorkflowDisable();
        }
        CurrentWorkflow = nextWorkflow;
        currentWorkflow.WorkflowEnable();
    }

    // Update is called once per frame
    void Update()
    {
        if(currentWorkflow == null)
        {
            return;
        }

        IWorkflow nextWorkflow = currentWorkflow.WorkflowUpdate();
        if(nextWorkflow != null) {
            Debug.Log($"changeWorkflow from {currentWorkflow.GetType().Name} to {nextWorkflow.GetType().Name}");
            currentWorkflow.WorkflowDisable();
            CurrentWorkflow = nextWorkflow;
            currentWorkflow.WorkflowEnable();
        }

    }
}
