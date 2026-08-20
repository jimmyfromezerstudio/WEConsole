using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Reflection;
using TMPro;
using UnityEngine;

/// <summary>
/// the ingame console
/// </summary>
namespace EZAStudios.WEConsole
{
    [RequireComponent(typeof(ConsoleUI))]
    public class Console : MonoBehaviour
    {
        [SerializeField] private bool allowCheats = false;

        private Dictionary<string, CommandNode> commandTree = new Dictionary<string, CommandNode>();
        private ConsoleUI ui;

        private static Console Instance;

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
                DontDestroyOnLoad(Instance);
            }
            else
            {
                Destroy(gameObject);
            }

            ui = GetComponent<ConsoleUI>();
        }

        private void Start()
        {
            GetCommands();
            GetCommandParameters();
        }

        private void GetCommands()
        {
            foreach (Assembly assembly in AppDomain.CurrentDomain.GetAssemblies())
            {
                foreach (Type type in assembly.GetTypes())
                {
                    foreach (MethodInfo method in type.GetMethods(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static))
                    {
                        CommandAttribute attribute = method.GetCustomAttribute<CommandAttribute>();

                        if (attribute != null)
                        {
                            RegisterCommand(method, attribute.Path, attribute.Description, attribute.IsCheat);
                        }
                    }
                }
            }
        }

        private void GetCommandParameters()
        {
            foreach (Assembly assembly in AppDomain.CurrentDomain.GetAssemblies())
            {
                foreach (Type type in assembly.GetTypes())
                {
                    foreach (MethodInfo method in type.GetMethods(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static))
                    {
                        ParameterAttribute attribute = method.GetCustomAttribute<ParameterAttribute>();

                        if (attribute != null)
                        {
                            RegisterCommandParameter(method, attribute.Path, attribute.Name, attribute.Index);
                        }
                    }
                }
            }
        }


        private void RegisterCommand(MethodInfo method, string path, string description, bool isCheat)
        {
            // find the path to the new node or create a new path to the new node
            string[] directories = path.Split('/');

            // find the command node in the root dictionary
            CommandNode node = null;
            if (!commandTree.TryGetValue(directories[0], out node))
            {
                // create a new command node if it does not exist
                CommandNode newNode = new CommandNode();
                newNode.commandName = directories[0];
                commandTree.Add(newNode.commandName, newNode);
                node = newNode;
            }

            // continue to find or create path
            for (int i = 1; i < directories.Length - 1; i++)
            {
                // get path if exists
                if (node.children.ContainsKey(directories[i]))
                {
                    node = node.children[directories[i]];
                }
                else // create path if not exists
                {
                    CommandNode newNode = new CommandNode();
                    newNode.commandName = directories[i];
                    node.children.Add(newNode.commandName, newNode);
                    node = newNode;
                }
            }

            // register the new node
            CommandNode newCommand = new CommandNode();
            newCommand.commandName = directories[directories.Length - 1];
            newCommand.commandPath = string.Join('/', directories);
            newCommand.description = description;
            newCommand.method = method;
            newCommand.isCheat = isCheat;

            // get default parameter names
            ParameterInfo[] parameters = method.GetParameters();
            newCommand.parameters = new MethodInfo[parameters.Length];
            newCommand.parameterNames = new string[parameters.Length];

            for (int i = 0; i < parameters.Length; i++)
            {
                newCommand.parameterNames[i] = parameters[i].Name;
            }

            // add new child node to parent node
            if(directories.Length > 1)
            {
                node.children.Add(newCommand.commandName, newCommand);
            }
            else // node is not a child node, replace root node but take children
            {
                if(node.children.Count > 0)
                {
                    newCommand.children = node.children;
                }
                commandTree[node.commandName] = newCommand;
            }


        }

        private void RegisterCommandParameter(MethodInfo method, string path, string name, int index)
        {
            // find command
            if (TryGetCommand(path, out CommandNode node, out object[] args, '/'))
            {
                // register parameter
                node.parameters[index] = method;
                node.parameterNames[index] = name;
            }
            else
            {
                UnityEngine.Debug.LogError("paramater for this command: \"" + path + "\" was not found");
            }
        }

        /// <summary>
        /// looks for a command with the path
        /// </summary>
        /// <param name="path"></param>
        /// <param name="node"></param>
        /// <param name="args"></param>
        /// <param name="splitter"></param>
        /// <returns></returns>
        public static bool TryGetCommand(string path, out CommandNode node, out object[] args, char splitter = ' ')
        {

            string[] directories = path.Split(splitter);

            // find the command node in the root dictionary
            node = null;
            if (Instance.commandTree.TryGetValue(directories[0], out node))
            {
                for (int i = 1; i < directories.Length; i++)
                {
                    // if this branch does not contain the next directory
                    if (node.children.ContainsKey(directories[i]))
                    {
                        node = node.children[directories[i]];
                    }
                    else
                    {
                        // end of directory is found, rest of path is args
                        args = new object[directories.Length - i];
                        for (int j = 0; j < args.Length; j++)
                        {
                            args[j] = directories[i + j];
                        }
                        return true;
                    }
                }

                // node has been found with no args
                args = Array.Empty<object>();
                return true;
            }
            else // cannot find command
            {
                args = null;
                return false;
            }

        }

        /// <summary>
        /// runs a command on the console
        /// </summary>
        /// <param name="command"></param>
        public static void RunCommand(string command)
        {
            if (TryGetCommand(command, out CommandNode node, out object[] args))
            {
                try
                {
                    ParameterInfo[] parameters = node.method.GetParameters();

                    if (node.isCheat)
                    {
                        if (!Instance.allowCheats)
                        {
                            LogWarning("Cheats are not allowed");
                            return;
                        }
                    }

                    int lastProvidedArgIndex = args.Length - 1;
                    object[] reconstructedArgs = new object[parameters.Length];
                    for (int i = 0; i < parameters.Length; i++)
                    {
                        // not enough arguments were given
                        if (i >= args.Length)
                        {
                            if (parameters[i].IsOptional == false)
                            {
                                LogError("Not enough parameters provided for this function");
                                return;
                            }

                            if (parameters[i].IsOptional == true)
                            {
                                reconstructedArgs[i] = parameters[i].DefaultValue;
                            }
                        }
                        else // parameter was given
                        {
                            reconstructedArgs[i] = args[i];
                        }
                    }

                    node.method.Invoke(null, reconstructedArgs);
                }
                catch (NullReferenceException ex)
                {
                    LogError("This command has no method attached to it :/");
                }
                catch (TargetParameterCountException ex)
                {
                    LogError("The number of parameters specified does not match the expected number. (Probably too many)");
                }
            }
            else
            {
                LogError($"Command \"{command}\" not found");
            }
        }

        /// <summary>
        /// displays a message on the console
        /// </summary>
        /// <param name="message"></param>
        public static void Log(string message)
        {
            StackTrace stackTrace = new StackTrace();
            MethodBase callingMethod = stackTrace.GetFrame(1).GetMethod();
            string caller = callingMethod.DeclaringType.Name;
            string time = GetTime();
            Instance.ui.DisplayMessage($"{time} {caller}: {message}");
        }

        /// <summary>
        /// displays a message on the console as a warning
        /// </summary>
        /// <param name="message"></param>
        public static void LogWarning(string message)
        {
            StackTrace stackTrace = new StackTrace();
            MethodBase callingMethod = stackTrace.GetFrame(1).GetMethod();
            string caller = callingMethod.DeclaringType.Name;
            string time = GetTime();
            Instance.ui.DisplayMessage($"<color=#ffe978><b>[!]</b> {time} {caller}: {message}</color>");
        }

        public static void LogError(string message)
        {
            StackTrace stackTrace = new StackTrace();
            MethodBase callingMethod = stackTrace.GetFrame(1).GetMethod();
            string caller = callingMethod.DeclaringType.Name;
            string time = GetTime();
            Instance.ui.DisplayMessage($"<color=#ff7878><b>[!]</b> {time} {caller}: {message}</color>");
        }

        /// <summary>
        /// auto complete for commands, will return false if command exists
        /// </summary>
        /// <param name="inputCommandKey"></param>
        public static bool TryFindSuggestion(string inputCommandKey, out List<string> outputKeys, out string parameterName)
        {
            outputKeys = new List<string>();
            parameterName = string.Empty;

            // if command already exists
            if (TryGetCommand(inputCommandKey, out CommandNode node, out object[] args))
            {
                if (args.Length <= 0)
                {
                    return false;
                }
                // show parameters instead
                if (node.parameters != null && node.parameters.Length > 0)
                {
                    int targetArg = args.Length - 1;
                    parameterName = node.parameterNames[targetArg];
                    if (node.parameters[targetArg] != null)
                    {
                        string[] suggestions = (string[])node.parameters[targetArg].Invoke(null, null);
                        foreach (string suggestion in suggestions)
                        {
                            if (suggestion.StartsWith((string)args[targetArg]))
                            {
                                outputKeys.Add(suggestion);
                            }
                        }
                        return true;
                    }
                }
            }

            // split commmands by space
            string[] commands = inputCommandKey.Split(' ');

            // if there is no root command
            if (commands.Length == 1)
            {
                // search through dictionary
                foreach (string key in Instance.commandTree.Keys)
                {
                    if (key.StartsWith(inputCommandKey))
                    {
                        outputKeys.Add(key);
                    }
                }
            }
            else if (commands.Length > 1)
            {
                // look for the root command
                // remove the incomplete command and create a new path
                string[] newPathCommands = new string[commands.Length - 1];
                for (int i = 0; i < newPathCommands.Length; i++)
                {
                    newPathCommands[i] = commands[i];
                }
                string newPath = string.Join(" ", newPathCommands);
                string incompleteCommand = inputCommandKey.Substring(newPath.Length + 1);

                // look for root command
                if (TryGetCommand(newPath, out CommandNode root, out object[] rootArgs))
                {
                    // avoid trying to create suggestions when there are extra args
                    if (rootArgs.Length <= 0)
                    {
                        // search through root dictionary
                        foreach (string key in root.children.Keys)
                        {
                            if (key.StartsWith(incompleteCommand))
                            {
                                outputKeys.Add(key);
                            }
                        }
                    }

                }
            }

            if (outputKeys.Count > 0)
            {
                return true;
            }
            else
            {
                return false;
            }
        }

        /// <summary>
        /// parses true or false for 'enabled' and 'disabled'
        /// </summary>
        /// <param name="enabled"></param>
        /// <param name="result"></param>
        /// <returns></returns>
        public static bool TryParseEnable(string enabled, out bool result)
        {
            if (enabled.Equals("enabled"))
            {
                result = true;
                return true;
            }
            else if (enabled.Equals("disabled"))
            {
                result = false;
                return true;
            }

            result = false;
            LogWarning("Please type 'enabled' or 'disabled'");
            return false;
        }

        /// <summary>
        /// parses integers
        /// </summary>
        /// <param name="input"></param>
        /// <param name="result"></param>
        /// <returns></returns>
        public static bool TryParseInt(string input, out int result)
        {
            if(int.TryParse(input, out result))
            {
                return true;
            }
            else
            {
                LogWarning("Please type a valid integer");
                return false;
            }
        }

        /// <summary>
        /// parses floating point numbers
        /// </summary>
        /// <param name="input"></param>
        /// <param name="result"></param>
        /// <returns></returns>
        public static bool TryParseFloat(string input, out float result)
        {
            if(float.TryParse(input, out result))
            {
                return true;
            }
            else
            {
                LogWarning("Please type a valid number");
                return false;
            }
        }

        /// <summary>
        /// returns the list "enabled", "disabled"
        /// </summary>
        /// <returns></returns>
        public static string[] DefaultEnableOptions()
        {
            return new string[]
            {
                "enabled",
                "disabled"
            };
        }

        public static void EnableCheats()
        {
            Instance.allowCheats = true;
        }

        public static void DisableCheats()
        {
            Instance.allowCheats = false;
        }

        public static string GetTime()
        {
            // get time
            DateTime currentTime = DateTime.Now;
            int hour = currentTime.Hour;
            int minute = currentTime.Minute;
            int second = currentTime.Second;
            string time = $"[{hour}:{minute}:{second}]";
            return time;
        }
    }
}
