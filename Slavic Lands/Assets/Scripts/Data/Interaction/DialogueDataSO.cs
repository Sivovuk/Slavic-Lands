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
        EndDialogue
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
    }
}