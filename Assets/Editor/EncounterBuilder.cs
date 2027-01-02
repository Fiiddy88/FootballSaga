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
            AddDictatorEncounters(encounters);
            AddLeJamesEncounters(encounters);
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
            Good("ROOOOOOW!!!", "ROOOOOOOOOW!!!",
                Ronald("You are a weird guy"),
                Person("*Smiles*")),
            Neutral("Row?", "Rooow...?",
                Ronald("Rooooooow?"),
                Person("row")),
            Bad("What?", "*mean mugs you*",
                Ronald("Sorry?"),
                Person("*Walks away*"))));

        encounters.Add(Build("Goaland_2", Goaland, 2, "Park",
            Lines(
                Ronald("Oh, there's that viking again."),
                Person("*sobs*"),
                Ronald("What's wrong, buddy?"),
                Person("Row :("),
                Ronald("Huh?"),
                Person("Row :(")),
            Good("Row :)", "Row... :) *smiles*",
                Ronald("There, there buddy"),
                Person("*Hugs you*")),
            Neutral("ROOOOOOW!!!", "...row. *wipes away a tear*",
                Ronald("You are a weird man"),
                Person("*Smiles*")),
            Bad("You building a boat?", "*walks away from you*",
                Ronald("Huh?"),
                Person(""))));

        encounters.Add(Build("Goaland_3", Goaland, 3, "Store",
            Lines(
                Ronald("What's up with you and row?"),
                Person("*Sits down on the floor and starts to row with his arms*"),
                Ronald("What the hell are you doing?"),
                Person("ROW ROW ROW"),
                Ronald("That's it, I'm out"),
                Person("*Points at a bucket*")),
            Good("*Bang on the bucket*", "ROOOOOOW!!! *rows across the shop floor*",
                Ronald("*You keep banging on the bucket until you both get kicked out*"),
                Person("*Smiles*")),
            Neutral("*Put the bucket on his head*", "Row?",
                Ronald("Is this not what you wanted?"),
                Person("*Starts hitting the bucket*")),
            Bad("*Walk away from the madness*", "ROOOOW!!!\n *Starts acting out the ending of Titanic*",
                Ronald("I've seen enough...or too much at this point"),
                Person(""))));

        encounters.Add(Build("Goaland_4", Goaland, 4, "TrainingGrounds",
            Lines(
                Person("Row."),
                Ronald("Row"),
                Person("ROW! *points at his legs, then at the goal*"),
                Ronald("Wait... rowing is how you shoot so hard?!"),
                Person("ROOOOOW *Belts it in the top corner*")),
            Good("*Sit down and start rowing with your arms*", "...Row. *a single tear rolls down his cheek*",
                Ronald(""),
                Person("")),
            Neutral("Row", "Row! *fist bump*",
                Ronald("*Smiles*"),
                Person("*Smiles*")),
            Bad("Call me ROWnald", "*Cringes and walks away*",
                Ronald("Hey! That was funny!!"),
                Person("NO IT WASN'T!"),
                Ronald("You talk?"))));
    }

    // ---------------- DICTATOR ----------------
    private static void AddDictatorEncounters(List<Encounter> encounters)
    {
        encounters.Add(Build("Dictator_1", Dictator, 1, "NightClub",
            Lines(
                Ronald("*Bumps into someone*"),
                Ronald("Watch it"),
                Person("*Gives you a death stare*"),
                Ronald("*Sees that a group is with him*"),
                Ronald("I'm sorry man, let me buy you and your friends something"),
                Person("They are not my friends. They are my teammates."),
                Person("For now....."),
                Ronald("Hey Bartender can we have 12 shots over here?"),
                Person("*one of the teammates cheers and spills on the Dictator*"),
                Person("*stares at him*"),
                Person("*Whole team freezes in fear*")),
            Good("*Stay silent*", "You play right? Can you play goalie?",
                Ronald("No I'm a striker"),
                Person("Too bad, we find someone else then, thank you for the shot")),
            Neutral("That will wash out", "*Shows a red stain on his sleeve*",
                Ronald("...that's not from the drink, is it?"),
                Person("No")),
            Bad("*Grab a napkin to help clean it*", "*As you grab for a napkin your shot spills on him*",
                Ronald("I'm so sorry"),
                Person("*Gives you the death stare*"))));

        encounters.Add(Build("Dictator_2", Dictator, 2, "FoodTruck",
            Lines(
                Ronald("*Bumps into someone....again*"),
                Ronald("*I'm sorry.... oh it's you again*"),
                Person("I don't know you, you play football?"),
                Ronald("Yeah, I'm kind of a big deal actually,"),
                Ronald("Wait, where is the dude who spilled on you?"),
                Person("What dude?"),
                Ronald("Uh..defender?"),
                Person("We don't have a defender no more")),
            Good("Don't ask any more questions", "You good defender?",
                Ronald("No, I'm a striker"),
                Person("I play striker, you defend?")),
            Neutral("So he left the team?", "You could say that",
                Ronald("What does that mean?"),
                Person("")),
            Bad("Try to leave", "I want a hotdog",
                Ronald("*You drop your hotdog on his shoes*"),
                Person("*Death stare*"))));

        encounters.Add(Build("Dictator_3", Dictator, 3, "Store",
            Lines(
                Person("*Bumps into someone once again, got to start looking where you are going*"),
                Ronald("Oh crap"),
                Person("Offside!"),
                Ronald("What?"),
                Person("It's a good football joke"),
                Ronald("Then why isn't your team laughing?"),
                Person("*Gives a death stare to the whole team*")),
            Good("I thought it was hilarious", "I like you, we should play together",
                Ronald("Well I'll see you all later"),
                Person("You will not see them again.....")),
            Neutral("*slowly walk away*", "*His team trembles as he stares at them*",
                Ronald(""),
                Person("")),
            Bad("I guess they are the ones offside now", "I don't get it",
                Ronald("*Walks slowly away*"),
                Person(""))));

        encounters.Add(Build("Dictator_4", Dictator, 4, "TrainingGrounds",
            Lines(
                Person("*Bumps into someone...You really should think about buying glasses..*"),
                Ronald("Not again"),
                Ronald("Wait? Who are those guys?"),
                Person("My team"),
                Ronald("That's a whole new squad"),
                Person("Old one had to go"),
                Person("We have space for one more, you should join us, you never told me your name?")),
            Good("My name is Ronald", "Never heard of you",
                Ronald("You will, I will become the best in the world"),
                Person("You think you are better than me?"),
                Ronald("Let's play 1 on 1"),
                Person("Ok, your funeral"),
                Ronald("*He must be the fastest player you have ever seen*"),
                Person("Last goal wins"),
                Ronald("*You take the ball from him, feint left so that he loses balance and belts it in the top corner*"),
                Person("What did you say your name was?"),
                Ronald("Ronald"),
                Person("You are my new idol Ronald, I believe in you"),
                Ronald("*Smiles*")),
            
            Neutral("I can't I'm under contract", "I fix that, what is your name?",
                Ronald("Uh...Lessley"),
                Person("You are THE LESSLEY?!"),
                Ronald("Yes....."),
                Person("You are the best ever!!!"),
                Ronald("Thank you...well I gotta go"),
                Person("Take care oh great one")),
            
            Bad("My name is Lessley", "You are THE LESSLEY?!",
                Ronald("Uh...yeah"),
                Person("*Stares at you in awe*"),
                Person("You look much different than on TV"),
                Ronald("Well the TV adds a few pounds...I need to start my training now.."),
                Person("You are my idol"),
                Ronald("What about Ronald?"),
                Person("I do not know who that is"),
                Ronald("*Your ego takes a hit*"),
                Ronald("Well I need to go now"),
                Person("Take care oh great one"))));
    }

    // ---------------- LEJAMES ----------------
    private static void AddLeJamesEncounters(List<Encounter> encounters)
    {
        encounters.Add(Build("LeJames_1", LeJames, 1, "TrainingGrounds",
            Lines(
                Ronald("*6 AM. Walks into the training grounds*"),
                Ronald("First one here. As always."),
                Ronald("*Someone is already training at the basketball court next to the pitch*"),
                Ronald("Who is that?"),
                Ronald("Wait that's that basketball superstar, I think his name is something french"),
                Person("Hey, you there, can you clean this spot over here?"),
                Ronald("*Starts looking around*"),
                Ronald("Talking to me?"),
                Person("You ain't the cleaner?"),
                Ronald("I'm Ronald, the king of football"),
                Person("You don't look that big to be a football player? You a kicker?"),
                Ronald("*You ignore him and put on shoes and start juggling your ball*"),
                Person("Oh you a soccer player, my bad"),
                Ronald("And you are?"),
                Person("I'm LeJames, The Goat, The King")),
            
            Good("I'm the Goat, I'm the King", "What did you say?",
                Ronald("I just told you I'm the king"),
                Person("Well there can't be two kings....."),
                Ronald("That we agree on....")),
            Neutral("*Ignore him*", "*Dunks the ball*",
                Person("I'm LeJames"),
                Person("Pleasure..."),
                Person("Well I guess I'll leave you to it then"),
                Ronald("As you should"),
                Person("Douche")),
            
            Bad("*Shoot the ball towards the basketball hoop*", "*Ball misses and the ball goes into the nearby water*",
                Person("You new to soccer?"),
                Ronald("......"),
                Ronald("*Starts to run around the field*"))));

        encounters.Add(Build("LeJames_2", LeJames, 2, "TrainingGrounds",
            Lines(
                Ronald("*5 AM this time*"),
                Ronald("Order restored, first one here"),
                Person("*Bounce. Bounce. Bounce.*"),
                Ronald("...how"),
                Person("*Looks over and then continues to train*"),
                Person("*Three-pointer. Swish*"),
                Ronald("*Laces up and shoots a free kick into the top corner*"),
                Person("*Three-pointer from further away. Swish*"),
                Ronald("*Places the ball even further back and drills it into the top corner*"),
                Person("*Shoots it from halfcourt. Swish*"),
                Ronald("*Goes to the corner flag and bends it in from there*"),
                Person("*Starts to run around the field*"),
                Ronald("*Runs up next to him then past him*"),
                Person("On your left"),
                Person("*Runs past you*"),
                Ronald("*Runs up shoulder to shoulder*"),
                Person("Race you to the corner flag")),
            Good("*Hold your pace and then full speed towards the end*", "*Runs past you at full force*",
                Person("*Starts to slow down*"),
                Ronald("*Goes full speed and passes LeJames to win the race*"),
                Ronald("*Keeps running around the pitch as LeJames hits the showers*")),
            Neutral("*Match his pace*", "*Both of you run shoulder to shoulder towards the flag*",
                Ronald("*Falls over in front of flag*"),
                Person("*Falls over in front of flag*"),
                Person("HaHaHa, Rematch tomorrow?"),
                Ronald("Urgh....")),
            Bad("*Go full speed!!!*", "*You run past LeJames at full speed*",
                Person("*Shakes his head*"),
                Ronald("*Starts to slow down*"),
                Person("Should have paced yourself better"),
                Person("*Runs past you and beats you to the corner flag*"),
                Ronald("I hate that guy"))));

        encounters.Add(Build("LeJames_3", LeJames, 3, "NightClub",
            Lines(
                Ronald("*Goes up to the bar*"),
                Ronald("Hey bartender, I'll have a bottle of your finest"),
                Person("Hey bartender, add one more, I'll pay for them"),
                Ronald("Oh it's you...Hey bartender add 2 more bottles for him and his friends"),
                Person("Ain't you here with your team? Hey bartender!! One bottle for everyone on his team ")),
            
            Good("*Hey bartender, drinks on me for the whole club*", "*Everyone cheers! RONALD, RONALD, RONALD!!*",
                Ronald("Guess I'm the king"),
                Person("*Leaves his drink and leaves the club*")),
            Neutral("Hey Bartender!!", "*You both go back and forth until the club closes*",
                Ronald("5am tomorrow?"),
                Person("4am"),
                Ronald("That's in like 2 hours"),
                Person("I know")),
            Bad("*Slam your card on the bar*", "So that will be 15 bottles?",
                Ronald("Yes, use my card"),
                Ronald("*Looks at the bar and sees that your card is gone*"),
                Person("It's ok, I got it"),
                Person("A king's gotta be humble right?"),
                Ronald("I'll pay you back for this......"))));

        encounters.Add(Build("LeJames_4", LeJames, 4, "TrainingGrounds",
            Lines(
                Ronald("*3:59 AM. Sneaks into the training grounds in the dark*"),
                Ronald("I did it!!"),
                Person("Oh hey you are here"),
                Ronald("*Sighs*"),
                Ronald("Let's settle this, I'll show you who the true king is"),
                Person("How you wanna do this?"),
                Ronald("*Picks up basketball*"),
                Person("*Walks up to the football*")),
            Good("Take a free throw", "*LeJames places the ball at the penalty spot*",
                Person("*Swish*"),
                Person("*Top corner*"),
                Ronald("*Swish*"),
                Person("*Top corner*"),
                Ronald("*Swish*"),
                Person("*Top corner*"),
                Ronald("*Falls down out of exhaustion*"),
                Person("*Falls down out of exhaustion*"),
                Person("We are equals, but there can only be one king"),
                Ronald("What about two kingdoms?"),
                Person("That sounds great")),
            Neutral("*Take a three pointer*", "*LeJames takes a freekick*",
                Ronald("*Miss*"),
                Person("*Miss*"),
                Ronald("*Miss*"),
                Person("*Miss*"),
                Ronald("*You both keep missing until the rest of your teams show up*"),
                Person("Same time tomorrow?"),
                Ronald("You bet")),
            Bad("Go for a dunk", "*LeJames starts to dribble some cones and charges towards the goal*",
                Ronald("*You miss the dunk and fall on your back*"),
                Person("*Tries to dribble then shoot but kicks his own leg and falls face first*"),
                Ronald("*The medical staff shows up 2 hours later and takes care of you both*"),
                Ronald("*You leave the medical center in a wheelchair and as you exit you see LeJames with a facemask*"),
                Ronald("This is not over!!!"),
                Person("Wouldn't dream about it"))));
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

    // Optional follow-up lines can be added after the response, e.g.
    // Neutral("answer", "response", Ronald("..."), Person("..."))
    private static EncounterChoice Good(string answer, string response, params DialogueLine[] followUpLines)
    {
        return Choice(answer, ChoiceOutcome.Good, response, followUpLines);
    }

    private static EncounterChoice Neutral(string answer, string response, params DialogueLine[] followUpLines)
    {
        return Choice(answer, ChoiceOutcome.Neutral, response, followUpLines);
    }

    private static EncounterChoice Bad(string answer, string response, params DialogueLine[] followUpLines)
    {
        return Choice(answer, ChoiceOutcome.Bad, response, followUpLines);
    }

    private static EncounterChoice Choice(string answer, ChoiceOutcome outcome, string response, DialogueLine[] followUpLines)
    {
        return new EncounterChoice
        {
            answerText = answer,
            outcome = outcome,
            responseText = response,
            followUpLines = followUpLines
        };
    }
}