using System;
using System.Collections.Generic;
using System.Reflection;

namespace EZAStudios.WEConsole
{
    public class CommandNode
    {
        public string commandName;
        public string commandPath;
        public string description;
        public bool isCheat = false;
        public MethodInfo method;

        public Dictionary<string, CommandNode> children = new Dictionary<string, CommandNode>();

        public MethodInfo[] parameters;
        public string[] parameterNames;

        public override string ToString()
        {
            return commandName;
        }
    }
}
