using System;
using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace EZAStudios.WEConsole
{
    public class ConsoleUI : MonoBehaviour
    {
        [SerializeField] private GameObject consoleTextSchematic;
        [SerializeField] private ScrollRect scrollRect;
        [SerializeField] private Transform textParent;
        [SerializeField] private GameObject consoleCanvas;
        [SerializeField] private TMP_InputField inputField;
        [SerializeField] private TextMeshProUGUI suggestionText;
        [SerializeField] private TextMeshProUGUI commandDescriptionText;
        [SerializeField] private TextMeshProUGUI CommandArgumentText;
        [SerializeField] private TextMeshProUGUI optionsOffsetText;
        [SerializeField] private GameObject optionsMenuParent;
        [SerializeField] private GameObject optionsTextSchematic;
        [SerializeField] private Color defaultColor;
        [SerializeField] private Color unselectedColor;

        private bool open;

        private List<string> commandOptions = new List<string>();
        private int selectionIndex = 0;
        private int currentCaretPosition;

        private List<GameObject> optionTexts = new List<GameObject>();

        private int maxOptions = 10;

        public static Action OnConsoleOpened;
        public static Action OnConsoleClosed;

        private static ConsoleUI Instance;

        private bool ShouldScroll
        {
            get
            {
                if (scrollRect.verticalNormalizedPosition <= 0.01 && open)
                {
                    return true;
                }
                return false;
            }
        }
        private void Awake()
        {
            // the console script does the destroying and ddol
            if(Instance == null)
            {
                Instance = this;
            }
        }

        private void Start()
        {
            optionsTextSchematic.SetActive(false);
            optionsMenuParent.SetActive(false);
            consoleTextSchematic.SetActive(false);
            inputField.onSubmit.AddListener(RunCommand);
            inputField.onValueChanged.AddListener(PredictNextCommand);
            inputField.lineType = TMP_InputField.LineType.SingleLine;
            CloseConsole();
        }

        public void DisplayMessage(string message)
        {
            // get time
            DateTime currentTime = DateTime.Now;
            int hour = currentTime.Hour;
            int minute = currentTime.Minute;
            int second = currentTime.Second;
            string time = $"[{hour}:{minute}:{second}]";

            // create message
            GameObject newConsoleText = Instantiate(consoleTextSchematic, textParent);
            newConsoleText.GetComponent<TextMeshProUGUI>().text = time + " " + message;
            newConsoleText.SetActive(true);

            // scroll down if at bottom
            if (ShouldScroll)
            {
                Invoke("ScrollDown", 0.0001f);
            }
        }

        private void ScrollDown()
        {
            LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)textParent);
            scrollRect.verticalNormalizedPosition = 0;
        }

        private void Select()
        {
            inputField.Select();
        }

        /// <summary>
        /// forces the console to close
        /// </summary>
        public static void CloseConsole()
        {
            OnConsoleClosed?.Invoke();
            Instance.consoleCanvas.SetActive(false);
            Instance.open = false;
        }

        /// <summary>
        /// forces the console to open
        /// </summary>
        public static void OpenConsole()
        {
            OnConsoleOpened?.Invoke();
            Instance.consoleCanvas.SetActive(true);
            Instance.open = true;
            Instance.inputField.ActivateInputField();
            Instance.Invoke("Select", 0.01f);
            Instance.ScrollDown();
            Instance.PredictNextCommand(Instance.inputField.text);
        }

        /// <summary>
        /// toggles the console to be opened or closed
        /// </summary>
        public static void ToggleConsole()
        {
            if (Instance.open)
            {
                CloseConsole();
            }
            else
            {
                OpenConsole();
            }
        }

        /// <summary>
        /// used to select the next option above
        /// </summary>
        public static void OptionSelectUp()
        {
            if (Instance.commandOptions.Count <= 0) { return; }

            if (Instance.selectionIndex > 0)
            {
                Instance.SelectOption(Instance.selectionIndex - 1);
            }
            else
            {
                Instance.SelectOption(Instance.commandOptions.Count - 1);
            }

            Instance.UpdateSelectedOptions();
            Instance.Invoke("SetCaretToEnd", 0.0001f);
        }

        /// <summary>
        /// used to select the next option below
        /// </summary>
        public static void OptionSelectDown()
        {
            if (Instance.commandOptions.Count <= 0) { return; }

            if (Instance.selectionIndex == Instance.commandOptions.Count - 1)
            {
                Instance.SelectOption(0);
            }
            else
            {
                Instance.SelectOption(Instance.selectionIndex + 1);
            }

            Instance.UpdateSelectedOptions();
            Instance.Invoke("SetCaretToEnd", 0.0001f);
        }

        private void SetCaretToEnd()
        {
            inputField.caretPosition = inputField.text.Length;
            inputField.selectionAnchorPosition = inputField.text.Length;
            inputField.selectionFocusPosition = inputField.text.Length;
        }

        private void SelectOption(int index)
        {
            selectionIndex = index;
            if (commandOptions.Count > 0)
            {
                ShowSuggestion(commandOptions[selectionIndex]);
            }

            UpdateSelectedOptions();
        }

        private void CreateOptionOffset(string text)
        {
            optionsOffsetText.text = string.Empty;

            string[] words = text.Split(' ');
            if (words.Length > 1)
            {
                string[] offsetWords = new string[words.Length - 1];
                for (int i = 0; i < words.Length - 1; i++)
                {
                    offsetWords[i] = words[i];
                }

                string offsetText = string.Join(" ", offsetWords);
                optionsOffsetText.text = offsetText + "-";
            }
        }

        private void ShowOptions()
        {
            // show options if options are available
            if (commandOptions.Count <= 0)
            {
                optionsMenuParent.SetActive(false);
                return;
            }
            optionsMenuParent.SetActive(true);

            // create option texts
            for (int i = 0; i < commandOptions.Count; i++)
            {
                GameObject newOption = Instantiate(optionsTextSchematic, optionsMenuParent.transform);
                newOption.GetComponent<TextMeshProUGUI>().text = commandOptions[i];
                newOption.SetActive(true);
                optionTexts.Add(newOption);
            }


        }

        private void UpdateSelectedOptions()
        {
            if (commandOptions.Count <= 0) { return; }
            // set all options to false
            foreach (GameObject option in optionTexts)
            {
                option.SetActive(false);
            }

            // find the first index to show if size is larger than maxsize
            int firstIndex = Mathf.Max(0, selectionIndex - maxOptions + 1);

            // find the count
            int count = Mathf.Min(commandOptions.Count - firstIndex, maxOptions);

            // show max options
            for (int i = firstIndex; i < count + firstIndex; i++)
            {
                optionTexts[i].SetActive(true);
            }

            // show all options as gray
            foreach (GameObject option in optionTexts)
            {
                option.GetComponent<TextMeshProUGUI>().color = unselectedColor;
            }
            optionTexts[selectionIndex].GetComponent<TextMeshProUGUI>().color = defaultColor;

            // force layout rebuild
            LayoutRebuilder.ForceRebuildLayoutImmediate(optionsMenuParent.GetComponent<RectTransform>());

        }

        private void ClearOptions()
        {
            commandOptions.Clear();
            for (int i = 0; i < optionTexts.Count; i++)
            {
                Destroy(optionTexts[i]);
            }
            optionTexts.Clear();
        }

        private void RunCommand(string text)
        {
            Console.RunCommand(text);
            inputField.text = "";
            inputField.ActivateInputField();
            Invoke("Select", 0.01f);
        }

        private void PredictNextCommand(string text)
        {
            ClearOptions();
            CreateOptionOffset(text);

            if (Console.TryFindSuggestion(text, out List<string> possibleCommmands, out string parameterName))
            {
                commandOptions.AddRange(possibleCommmands);

                //if (!parameterName.Equals(string.Empty))
                //{
                //    print("parameter name: " + parameterName);
                //}
            }

            if (possibleCommmands.Count > 0)
            {
                ShowSuggestion(possibleCommmands[0]);
            }
            else
            {
                ClearSuggestion();
            }

            // show preview command if exists
            if (Console.TryGetCommand(text, out CommandNode node, out object[] args))
            {
                if (node.method != null)
                {
                    ShowPreviewCommand(node.commandPath, node.parameterNames, args, node.description);
                }
                else
                {
                    ClearPreviewCommand();
                }
            }
            else
            {
                ClearPreviewCommand();
            }

            ShowOptions();
            SelectOption(0);
        }

        private void ShowSuggestion(string text)
        {
            // shows the autocomplete suggestion on the input field
            string[] commands = inputField.text.Split(' ');
            string incompleteCommand = string.Empty;
            if (commands.Length > 0)
            {
                incompleteCommand = commands[commands.Length - 1];
            }

            string restOfCommand = text.Substring(incompleteCommand.Length);

            string invisibleText = $"<alpha=#00>{inputField.text}";
            suggestionText.text = $"{invisibleText}<alpha=#FF>{restOfCommand}";
        }

        private void ClearSuggestion()
        {
            suggestionText.text = "";
        }

        private void ShowPreviewCommand(string path, string[] commandArguments, object[] args, string description)
        {
            string[] paths = path.Split("/");
            StringBuilder sb = new StringBuilder();
            for (int i = 0; i < paths.Length; i++)
            {
                // name of command
                if (i == paths.Length - 1)
                {
                    string commandName = $"<color=#ffdc3c>{paths[i]}</color>";
                    sb.Append(commandName);
                }
                else // directory
                {
                    string pathName = $"<color=#39e60a>{paths[i]}</color>";
                    string slash = $"<color=#bdbdbd>/</color>";
                    sb.Append(pathName);
                    sb.Append('/');
                }
            }

            sb.Append(" ");

            // arguments
            for (int i = 0; i < commandArguments.Length; i++)
            {
                // if this arg is currently being typed
                string arg = commandArguments[i];
                int lastArgIndex = args.Length - 1;

                if (i == lastArgIndex)
                {
                    arg = $"<b><color=#5debfe>{arg}</color></b> ";
                }
                else
                {
                    arg = $"<color=#5debfe>{arg}</color> ";
                }

                sb.Append(arg);
            }

            CommandArgumentText.text = sb.ToString();

            commandDescriptionText.text = description;
        }

        private void ClearPreviewCommand()
        {
            CommandArgumentText.text = "";
            commandDescriptionText.text = "";
        }

        private void ShowSuggestionOptions(string[] options)
        {

        }

        /// <summary>
        /// auto fills the suggestion on the command
        /// </summary>
        public static void AutoFillCommand()
        {
            if (Instance.commandOptions.Count <= 0) { return; }

            // create complete command
            string[] commands = Instance.inputField.text.Split(' ');
            string incompleteCommand = string.Empty;
            if (commands.Length > 0)
            {
                incompleteCommand = commands[commands.Length - 1];
            }
            string currentSuggestion = Instance.commandOptions[Instance.selectionIndex];
            string restOfCommand = currentSuggestion.Substring(incompleteCommand.Length);
            string fullCommand = Instance.inputField.text + restOfCommand;

            // apply complete command
            Instance.inputField.text = fullCommand;
            Instance.Invoke("SetCaretToEnd", 0.0001f);
            Instance.PredictNextCommand(fullCommand);
        }
    }

}
