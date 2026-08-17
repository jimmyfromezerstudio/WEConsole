using System.Collections.Generic;
using System;

namespace EZAStudios.WEConsole
{
    /// <summary>
    /// The function this attribute is attached to will become a console command
    /// </summary>
    [AttributeUsage(AttributeTargets.Method)]
    public class CommandAttribute : Attribute
    {
        public string Path { get; }
        public string Description { get; }

        public bool IsCheat { get; }

        public CommandAttribute(string path, string description, bool isCheat)
        {
            Path = path;
            Description = description;
            IsCheat = isCheat;
        }

    }

    /// <summary>
    /// Not required, but gives suggestions to the console when typing attributes
    /// </summary>
    [AttributeUsage(AttributeTargets.Method)]
    public class ParameterAttribute : Attribute
    {
        public string Path { get; }
        public int Index { get; }
        public string Name { get; }

        public ParameterAttribute(string path, int index, string name)
        {
            Path = path;
            Name = name;
            Index = index;
        }
    }
}
