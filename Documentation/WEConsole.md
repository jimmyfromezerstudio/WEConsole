# Worlds Edge Console Documentation

This is a console system that probably works well.

# Setup Input

Create a script or use other scripts to handle input.

Inputs:

```
ConsoleUI.OpenConsole - opens console
ConsoleUI.CloseConsole - closes console
ConsoleUI.ToggleConsole - toggles console on or off
ConsoleUI.OptionSelectUp - selects option above
ConsoleUI.OptionSelectDown - selects option below
ConsoleUI.AutoFillCommand - auto fills suggestion
```

Actions that should be subcribed to:

```
ConsoleUI.ConsoleClosed - called after console closes
ConsoleUI.ConsoleOpened - called after console opens
```

Example:

```csharp
public class ConsoleInput : MonoBehaviour
{
    private static ConsoleInput Instance;

    private void Awake()
    {
        if(Instance == null)
        {
            Instance = this;

            ConsoleUI.OnConsoleClosed += OnConsoleClosed;
            ConsoleUI.OnConsoleOpened += OnConsoleOpened;
        }
        else
        {
            Destroy(gameObject);
        }
    }

    private void Start()
    {
        NewInputManager.openConsoleAction += ToggleConsole;
        NewInputManager.upAction += OptionSelectUp;
        NewInputManager.downAction += OptionSelectDown;
        NewInputManager.tabAction += AutoFillCommand;
    }

    private void ToggleConsole()
    {
        ConsoleUI.ToggleConsole();
    }

    private void OptionSelectUp()
    {
        ConsoleUI.OptionSelectUp();
    }

    private void OptionSelectDown()
    {
        ConsoleUI.OptionSelectDown();
    }

    private void AutoFillCommand()
    {
        ConsoleUI.AutoFillCommand();
    }

    private void OnConsoleOpened()
    {
        NewInputManager.Instance.DisableControls();
    }

    private void OnConsoleClosed()
    {
        NewInputManager.Instance.EnableControls();
    }
}
```

# Creating Commands

Commands are created using the [command] attribute.

Example:
```csharp
[Command("examples/command", "this is for an example", false)]
public static void ExampleCommand(string arg1, string arg2)
{
    Console.Log("testing");
}
```

Declaration:

```csharp
[Command(string path, string description, bool isCheat)]
```

| Argument| Description |
|-|-|
| path | path to target command |
| description | description of command that is displayed when the command is typed |
| isCheat | only runs when cheats are enabled |

----

The path parameter is the directory for the command. Command directories should be written in all lowercase with no spaces.

Root commands are commands that contain other commands:

```csharp
[Command("examples", "a group of command", false)]
public static void Examples()
{
    Console.Log("examples");
}
```

Root commands are not allowed to have any arguments and they will be ignored.

The description parameter is the description for the command. This shows up after typing the command in the console.

The isCheat parameter is for marking commands as cheats. Commands marked as a cheat cannot be run unless cheats are enabled using the Console.EnableCheats function.

# Creating Parameters

Parameters can be added to commands by adding string parameters to the command function. Any amount of parameters can be added to a command.

Parameter suggestions can be added using a function using the [Parameter] attribute that returns an array of strings.

Example:
```csharp
[Parameter("examples/command", 0, "arg1")]
public static string[] ExampleCommand_Arg1Suggestion()
{
    return new string[]
    {
        "item 1",
        "item 2"
    };
}
```

Declaration:

```csharp
[Parameter(string path, int index, string name)]
```

| Argument| Description |
|-|-|
| path | path to target command |
| index | index of target parameter |
| name | name of target parameter |

The name parameter and the name of the parameter on the command function should match.