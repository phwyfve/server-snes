using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Zenject;

public class WorkflowManager : MonoBehaviour
{

    protected IWorkflow currentWorkflow;

    IWorkflow CurrentWorkflow { get { return currentWorkflow; } set { currentWorkflow = value; } }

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
