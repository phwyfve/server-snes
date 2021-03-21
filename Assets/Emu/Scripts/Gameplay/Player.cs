using System;
using Zenject;
using UnityEngine;

public enum GamepadInput
{
    ButtonB,
    ButtonY,
    Select,
    Start,
    Up,
    Down,
    Left,
    Right,
    ButtonA,
    ButtonX,
    ButtonL,
    ButtonR
}


public class Keyboard
{
    public void SetKeyMapping(KeyCode code, GamepadInput input)
    {
        keyboardMapping[(int)input] = code;
    }

    public KeyCode[] keyboardMapping = new KeyCode[13];
    public int InputState = 0;

    public Keyboard()
    {
        keyboardMapping[(int)GamepadInput.Up] = KeyCode.UpArrow;
        keyboardMapping[(int)GamepadInput.Down] = KeyCode.DownArrow;
        keyboardMapping[(int)GamepadInput.Left] = KeyCode.LeftArrow;
        keyboardMapping[(int)GamepadInput.Right] = KeyCode.RightArrow;
        keyboardMapping[(int)GamepadInput.Start] = KeyCode.Return;
        keyboardMapping[(int)GamepadInput.Select] = KeyCode.Space;
        keyboardMapping[(int)GamepadInput.ButtonA] = KeyCode.A;
        keyboardMapping[(int)GamepadInput.ButtonX] = KeyCode.Z;
        keyboardMapping[(int)GamepadInput.ButtonR] = KeyCode.E;
        keyboardMapping[(int)GamepadInput.ButtonB] = KeyCode.Q;
        keyboardMapping[(int)GamepadInput.ButtonY] = KeyCode.S;
        keyboardMapping[(int)GamepadInput.ButtonL] = KeyCode.D;
    }

}

public class Player : MonoBehaviour
{
    Keyboard keyboard = new Keyboard();

    [Inject]
    NetworkDataManager networkDataManager;

    void Update()
    {

        if(networkDataManager.CurrentMatch == null)
        {
            return;
        }

        int currentState = keyboard.InputState;
        // Keys pressed
        foreach(var value in Enum.GetValues(typeof(GamepadInput)))
        {
            if (Input.GetKeyDown(keyboard.keyboardMapping[(int)value]))
            {
                currentState |= (1 << (int)value);
            }
            if (Input.GetKeyUp(keyboard.keyboardMapping[(int)value]))
            {
                currentState &= ~(1 << (int)value);
            }
        }

        if(currentState != keyboard.InputState)
        {
            //Send new input to server
            keyboard.InputState = currentState;
            networkDataManager.SendData(new NetworkDataContainer
            {
                opCode = networkDataManager.CurrentMatch.PlayerNumber,
                data = keyboard.InputState.ToString()
            });
        }

    }
}
