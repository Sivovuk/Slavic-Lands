using System;
using System.Collections.Generic;
using UnityEngine;

namespace Data.Interaction
{
    /// <summary>
    /// What happens when the player picks a dialogue response.
    /// </summary>
    public enum DialogueResponseAction
    {
        [Tooltip("Continue with the dialogue assigned in Next Dialogue (closes if empty).")]
        ContinueDialogue,
        [Tooltip("Close the dialogue and open the speaking NPC's shop.")]
        OpenShop,
        [Tooltip("Close the dialogue.")]
        EndDialogue,
        [Tooltip("Phase 3: close the dialogue and open the smith's upgrade window.")]
        OpenUpgrades,
        [Tooltip("Phase 3: the cook turns all raw meat into cooked meat (small Groš fee per piece).")]
        CookMeat,
        [Tooltip("Runs the response's code callback (runtime dialogues: quests, small talk).")]
        Custom
    }

    /// <summary>
    /// A single player response shown as a button after the last sentence.
    /// </summary>
    [Serializable]
    public class DialogueResponse
    {
        [Tooltip("Text shown on the response button.")]
        public string Text;

        [Tooltip("What this response does when clicked.")]
        public DialogueResponseAction Action = DialogueResponseAction.ContinueDialogue;

        [Tooltip("Dialogue started when Action is ContinueDialogue.")]
        public DialogueDataSO NextDialogue;

        /// <summary>Code callback for <see cref="DialogueResponseAction.Custom"/> (not serialized).
        /// Runs after the dialogue closed, unless it started a new dialogue itself.</summary>
        [NonSerialized] public Action Callback;
    }

    /// <summary>
    /// Put on an NPC (next to NPCDialogueTrigger) to build its dialogue at runtime instead of using a fixed asset,
    /// e.g. the village elder's quests or random small talk.
    /// </summary>
    public interface IDialogueProvider
    {
        /// <summary>Returns the dialogue to show now, or null to fall back to the trigger's DialogueDataSO.</summary>
        DialogueDataSO BuildDialogue();
    }

    /// <summary>
    /// ScriptableObject to store dialogue data for NPCs, interactions, etc.
    /// Sentences are advanced with Continue (click / E). If Responses are set,
    /// they are shown as buttons after the last sentence instead of closing the dialogue.
    /// </summary>
    [CreateAssetMenu(fileName = "New Dialogue", menuName = "Interaction/Dialogue")]
    public class DialogueDataSO : ScriptableObject
    {
        // Array of sentences that make up the dialogue.
        // TextArea allows editing multiple lines per entry in the inspector (min 2, max 5 lines shown)
        [TextArea(2,5)]
        public string[] Sentences;

        [Tooltip("Optional player responses shown after the last sentence. Leave empty for a continue-only dialogue.")]
        public List<DialogueResponse> Responses = new List<DialogueResponse>();

        public bool HasResponses => Responses != null && Responses.Count > 0;

        /// <summary>Creates a throw-away runtime dialogue (not saved as an asset).</summary>
        public static DialogueDataSO CreateRuntime(params string[] sentences)
        {
            var data = CreateInstance<DialogueDataSO>();
            data.name = "RuntimeDialogue";
            data.hideFlags = HideFlags.DontSave;
            data.Sentences = sentences;
            return data;
        }

        public DialogueDataSO AddResponse(string text, DialogueResponseAction action, Action callback = null)
        {
            Responses.Add(new DialogueResponse { Text = text, Action = action, Callback = callback });
            return this;
        }
    }
}