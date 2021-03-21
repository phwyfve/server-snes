using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Zenject;

public class EmuClientWorkflow : WorkflowManager
{
    [Inject]
    MenuWorkflow menuWorkflow;

    // Start is called before the first frame update
    void Start()
    {
        currentWorkflow = menuWorkflow;
    }

}
