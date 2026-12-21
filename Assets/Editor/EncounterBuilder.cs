using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;


public static class EncounterBuilder
{
    private const string EncounterFolder = "Assets/Data/GoOut/Encounters";

    // Which Person asset is which character
    private const string Goaland = "PersonA";
    private const string Dictator = "PersonB";
    private const string LeJames = "PersonC";

    [MenuItem("FootballSaga/Build Encounters")]
    private static void BuildEncounters()
    {
        if (!AssetDatabase.IsValidFolder(EncounterFolder))
        {
            Debug.LogError($"EncounterBuilder: the folder '{EncounterFolder}' doesn't exist.");
            return;
        }

        List<Encounter> encounters = new List<Encounter>();

        try
        {
            AddGoalandEncounters(encounters);
            //AddDictatorEncounters(encounters); TURN ON AGAIN
            //AddLeJamesEncounters(encounters);  TURN ON AGAIN
        }
        catch (System.Exception exception)
        {
            Debug.LogError($"EncounterBuilder: {exception.Message}");
            return;
        }

        AssetDatabase.SaveAssets();
        FillGoOutController(encounters);
        Debug.Log($"EncounterBuilder: built {encounters.Count} encounters in {EncounterFolder}.");
    }

    // ---------------- GOALAND ----------------
    private static void AddGoalandEncounters(List<Encounter> encounters)
    {
        encounters.Add(Build("Goaland_1", Goaland, 1, "NightClub",
            Lines(
                Ronald("Hmm... isn't that the goal-scoring viking? Maybe he can give me some tips."),
                Ronald("Hey! Over here! I have a question for you!"),
                Person("Row?"),
                Ronald("Uh... can you help me with my goal scoring?"),
                Person("Rooow!"),
                Ronald("Yes, yes, row, row, row your boat. Can you help me or not?"),
                Person("ROOOOOOW!!!")),
            Good("ROOOOOOW!!!", "ROOOOOOOOOW!!!"),
            Neutral("Row?", "Rooow...?"),
            Bad("What?", "*mean mugs you*")));

        encounters.Add(Build("Goaland_2", Goaland, 2, "Park",
            Lines(
                Ronald("Oh, there's that viking again."),
                Person("*sobs*"),
                Ronald("What's wrong, buddy?"),
                Person("Row :("),
                Ronald("Huh?"),
                Person("Row :(")),
            Good("Row :)", "Row... :) *smiles*"),
            Neutral("ROOOOOOW!!!", "...row. *wipes away a tear*"),
            Bad("You building a boat?", "*walks away from you*")));

        encounters.Add(Build("Goaland_3", Goaland, 3, "Store",
            Lines(
                Ronald("Whats up with you and row?"),
                Person("*Sits down on the floor and starts to row with his arms*"),
                Ronald("What the hell are you doing?"),
                Person("ROW ROW ROW"),
                Ronald("Thats it, im out"),
                Person("*Points at a bucket*")),
            Good("*Bang on the bucket*", "ROOOOOOW!!! *rows across the shop floor*"),
            Neutral("*Put the bucket on his head*", "Row?"),
            Bad("*Walk away from the madness*", "ROOOOW!!!\n *Starts acting out the ending of Titanic*")));

        encounters.Add(Build("Goaland_4", Goaland, 4, "TrainingGrounds",
            Lines(
                Person("Row."),
                Ronald("Row"),
                Person("ROW! *points at his legs, then at the goal*"),
                Ronald("Wait... rowing is how you shoot so hard?!"),
                Person("ROOOOOW *Belts it in the top corner*")),
            Good("*Sit down and start rowing with your arms*", "...Row. *a single tear rolls down his cheek*"),
            Neutral("Row", "Row! *fist bump*"),
            Bad("Call me ROWnaldo", "*Cringes and walks away*")));
    }

    // ---------------- DICTATOR ----------------
    private static void AddDictatorEncounters(List<Encounter> encounters)
    {
        encounters.Add(Build("Dictator_1", Dictator, 1, "NightClub",
            Lines(
                Ronald(""),
                Person(""),
                Ronald(""),
                Person("")),
            Good("", ""),
            Neutral("", ""),
            Bad("", "")));

        encounters.Add(Build("Dictator_2", Dictator, 2, "FoodTruck",
            Lines(
                Person(""),
                Ronald(""),
                Person(""),
                Ronald(""),
                Person("")),
            Good("", ""),
            Neutral("", ""),
            Bad("", "")));

        encounters.Add(Build("Dictator_3", Dictator, 3, "Park",
            Lines(
                Ronald(""),
                Person(""),
                Person(""),
                Ronald("Y"),
                Person("")),
            Good("", ""),
            Neutral("", ""),
            Bad("", "")));

        encounters.Add(Build("Dictator_4", Dictator, 4, "Store",
            Lines(
                Person(""),
                Person(""),
                Ronald(""),
                Person("")),
            Good("", ""),
            Neutral("", ""),
            Bad("", "")));
    }

    // ---------------- LEJAMES ----------------
    private static void AddLeJamesEncounters(List<Encounter> encounters)
    {
        encounters.Add(Build("LeJames_1", LeJames, 1, "TrainingGrounds",
            Lines(
                Person(""),
                Ronald(""),
                Person(""),
                Ronald(""),
                Person("")),
            Good("", ""),
            Neutral("", ""),
            Bad("", "")));

        encounters.Add(Build("LeJames_2", LeJames, 2, "Store",
            Lines(
                Person(""),
                Ronald(""),
                Person(""),
                Person("")),
            Good("", ""),
            Neutral("", ""),
            Bad("", "")));

        encounters.Add(Build("LeJames_3", LeJames, 3, "FoodTruck",
            Lines(
                Person(""),
                Ronald(""),
                Person("")),
            Good("", ""),
            Neutral("", ""),
            Bad("", "")));

        encounters.Add(Build("LeJames_4", LeJames, 4, "NightClub",
            Lines(
                Person(""),
                Person(""),
                Ronald(""),
                Person("")),
            Good("", ""),
            Neutral("", ""),
            Bad("", "")));
    }

   

    private static Encounter Build(string assetName, string personName, int meetingNumber, string locationName,
        DialogueLine[] lines, params EncounterChoice[] choices)
    {
        string path = $"{EncounterFolder}/{assetName}.asset";
        Encounter encounter = AssetDatabase.LoadAssetAtPath<Encounter>(path);
        bool isNew = encounter == null;

        if (isNew)
        {
            encounter = ScriptableObject.CreateInstance<Encounter>();
        }

        encounter.person = FindAsset<EncounterPerson>(personName);
        encounter.meetingNumber = meetingNumber;
        encounter.location = FindAsset<EncounterLocation>(locationName);
        encounter.dialogueLines = lines;
        encounter.choices = choices;

        if (isNew)
        {
            AssetDatabase.CreateAsset(encounter, path);
        }
        else
        {
            EditorUtility.SetDirty(encounter);
        }

        return encounter;
    }

    // Finds an asset by name
    private static T FindAsset<T>(string assetName) where T : Object
    {
        string wantedName = Normalise(assetName);

        foreach (string guid in AssetDatabase.FindAssets($"t:{typeof(T).Name}"))
        {
            T asset = AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(guid));

            if (asset != null && Normalise(asset.name) == wantedName)
            {
                return asset;
            }
        }

        throw new System.Exception($"Could not find a {typeof(T).Name} asset called '{assetName}'.");
    }

    private static string Normalise(string text)
    {
        return text.Replace(" ", "").Replace("_", "").ToLowerInvariant();
    }

    // Puts all encounters into the GoOutController
    private static void FillGoOutController(List<Encounter> encounters)
    {
        GoOutController controller = Object.FindAnyObjectByType<GoOutController>();

        if (controller == null)
        {
            Debug.LogWarning("EncounterBuilder: open the Hub scene and run it again to fill in GoOutController's list automatically.");
            return;
        }

        SerializedObject serializedController = new SerializedObject(controller);
        SerializedProperty encounterList = serializedController.FindProperty("encounters");
        encounterList.arraySize = encounters.Count;

        for (int index = 0; index < encounters.Count; index++)
        {
            encounterList.GetArrayElementAtIndex(index).objectReferenceValue = encounters[index];
        }

        serializedController.ApplyModifiedProperties();
        EditorSceneManager.MarkSceneDirty(controller.gameObject.scene);
    }

    private static DialogueLine[] Lines(params DialogueLine[] lines)
    {
        return lines;
    }

    private static DialogueLine Ronald(string text)
    {
        return new DialogueLine { speaker = Speaker.Ronald, text = text };
    }

    private static DialogueLine Person(string text)
    {
        return new DialogueLine { speaker = Speaker.Person, text = text };
    }

    private static EncounterChoice Good(string answer, string response)
    {
        return new EncounterChoice { answerText = answer, outcome = ChoiceOutcome.Good, responseText = response };
    }

    private static EncounterChoice Neutral(string answer, string response)
    {
        return new EncounterChoice { answerText = answer, outcome = ChoiceOutcome.Neutral, responseText = response };
    }

    private static EncounterChoice Bad(string answer, string response)
    {
        return new EncounterChoice { answerText = answer, outcome = ChoiceOutcome.Bad, responseText = response };
    }
}