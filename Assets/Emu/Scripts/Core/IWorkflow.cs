using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public interface IWorkflow 
{
    void WorkflowEnable();
    void WorkflowDisable();
    IWorkflow WorkflowUpdate();
}



