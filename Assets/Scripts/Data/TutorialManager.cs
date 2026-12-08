using TMPro;
using UnityEngine;
using UnityEngine.UI;
using System.Collections;

public class TutorialManager : MonoBehaviour
{
    public Canvas UI;
    public TMP_Text TextLabel;
    public Image Icon;
    public TMP_Text AdvanceLabel;

    [SerializeField] private float typewriterSpeed = 35f;

    private Coroutine typingCoroutine;
    private string advanceText = "";

    [SerializeField] private FishingCastManager castManager;

    [SerializeField] private Canvas PlayerUI;

    public readonly string[] TutorialSteps =
    {
        "Greetings",
        "Casting0",
        "Casting",
        "Waiting",
        "Catching0",
        "Catching1",
        "Catching2",
        "FirstCatch0",
        "FirstCatch1",
        "Index0",
        "Index1",
        "Index2",
        "Inventory0",
        "Inventory1",
        "Inventory2",
        "FirstProfit0",
        "FirstProfit1",
        "FirstProfit2",
        "FirstProfit3",
        "Radio0",
        "Radio1",
        "Radio2",
        "Radio3",
        "Conclusion0",
        "Conclusion1",
        "Conclusion2",
        "Conclusion3",
        "Conclusion4",
        "End",
    };

    public string CurrentStep => TutorialSteps[PlayerData.Data.TutorialProgress];

    public TutorialConditions AdvanceCondition = TutorialConditions.Click;

    public void AdvanceTutorial(TutorialConditions condition)
    {
        // Finish typing without advancing
        if ((condition == TutorialConditions.SpaceBar || condition == TutorialConditions.Click) && typingCoroutine != null)
        {
            FinishTyping();
            return;
        }

        if (condition != AdvanceCondition) return;

        if (PlayerData.Data.TutorialProgress >= TutorialSteps.Length - 1)
            return;

        PlayerData.Data.TutorialProgress++;

        PlayerData.SaveGameData();

        ShowCurrentStep();
    }

    public void TypeWrite(string text)
    {
        if (typingCoroutine != null)
            StopCoroutine(typingCoroutine);

        typingCoroutine = StartCoroutine(TypeWriter(text));
    }

    private IEnumerator TypeWriter(string text)
    {
        TextLabel.text = text;
        TextLabel.maxVisibleCharacters = 0;

        for (int i = 0; i <= text.Length; i++)
        {
            TextLabel.maxVisibleCharacters = i;

            yield return new WaitForSeconds(1f / typewriterSpeed);
        }

        typingCoroutine = null;
    }

    public void FinishTyping()
    {
        if (typingCoroutine == null)
            return;

        StopCoroutine(typingCoroutine);
        TextLabel.maxVisibleCharacters = TextLabel.text.Length;
        typingCoroutine = null;
    }

    public void ShowCurrentStep()
    {
        UI.enabled = true;
        switch (CurrentStep)
        {
            case "Greetings":
                TextLabel.text = "Greetings, fisherman!";
                AdvanceCondition = TutorialConditions.SpaceBar;
                advanceText = "Space";
                break;

            case "Casting0":
                TextLabel.text = "Go to the shore to begin fishing";
                AdvanceCondition = TutorialConditions.Shore;
                advanceText = "Go to the shore";
                break;

            case "Casting":
                TextLabel.text = "Press E to cast your line!";
                AdvanceCondition = TutorialConditions.E;
                advanceText = "E";
                break;

            case "Waiting":
                TextLabel.text = "Sit and wait.";
                AdvanceCondition = TutorialConditions.Waited;
                advanceText = "Wait";
                break;

            case "Catching0":
                TextLabel.text = "Nice you got a bite!";
                AdvanceCondition = TutorialConditions.Click;
                advanceText = "Left Click";
                break;

            case "Catching1":
                TextLabel.text = "Click on your LeftMouseButton to begin reeling!";
                AdvanceCondition = TutorialConditions.Click;
                advanceText = "Left Click";
                break;

            case "Catching2":
                TextLabel.text = "Remember to time your clicks to imitate the fish's movements";
                AdvanceCondition = TutorialConditions.Waited;
                advanceText = "Catch Fish";
                break;

            case "FirstCatch0":
                TextLabel.text = "You caught it!";
                AdvanceCondition = TutorialConditions.SpaceBar;
                advanceText = "Space";
                break;

            case "FirstCatch1":
                TextLabel.text = "Every fish you catch will be stamped in your fishing book.";
                AdvanceCondition = TutorialConditions.SpaceBar;
                advanceText = "Space";
                break;

            case "Index0":
                TextLabel.text = "Press TAB to open your fishing book!";
                AdvanceCondition = TutorialConditions.TAB;
                advanceText = "TAB";
                castManager.HideCaughtFishUI();
                break;

            case "Index1":
                TextLabel.text = "This is where you can see and read about all the fish you've caught!";
                AdvanceCondition = TutorialConditions.SpaceBar;
                advanceText = "Space";
                break;

            case "Index2":
                TextLabel.text = "Click on the fish you just caught to read about its data!";
                AdvanceCondition = TutorialConditions.ClickFish;
                advanceText = "Left Click Fish";
                break;

            case "Inventory0":
                TextLabel.text = "But data alone wont do you any good! Click on the Inventory button to open your Inventory.";
                AdvanceCondition = TutorialConditions.ClickInventory;
                advanceText = "Left Click Inventory";
                break;

            case "Inventory1":
                TextLabel.text = "This is where all the fish you catch will be stored.";
                AdvanceCondition = TutorialConditions.SpaceBar;
                advanceText = "Space";
                break;

            case "Inventory2":
                TextLabel.text = "To close the inventory press TAB again";
                AdvanceCondition = TutorialConditions.TAB;
                advanceText = "Space";
                break;

            case "FirstProfit0":
                TextLabel.text = "Now lets go and make you rich! close the inventory and head towards the fisherman at the booth.";
                AdvanceCondition = TutorialConditions.Booth;
                advanceText = "Go to shop";
                break;

            case "FirstProfit1":
                TextLabel.text = "Heya! You made it to the shop.";
                AdvanceCondition = TutorialConditions.SpaceBar;
                advanceText = "Space";
                break;

            case "FirstProfit2":
                TextLabel.text = "This is where you will be selling your fish and upgrading your stats";
                AdvanceCondition = TutorialConditions.SpaceBar;
                advanceText = "Space";
                break;

            case "FirstProfit3":
                TextLabel.text = "Walk away from the fisherman to close the shop";
                AdvanceCondition = TutorialConditions.BoothClose;
                advanceText = "Walk away from shop";
                break;

            case "Radio0":
                TextLabel.text = "Lastly theres the radio";
                AdvanceCondition = TutorialConditions.SpaceBar;
                advanceText = "Space";
                break;

            case "Radio1":
                TextLabel.text = "Press the Enter key to open the radio";
                AdvanceCondition = TutorialConditions.Enter;
                advanceText = "Enter";
                break;

            case "Radio2":
                TextLabel.text = "Here you change the Music genre and the volume however you desire";
                AdvanceCondition = TutorialConditions.SpaceBar;
                advanceText = "Space";
                break;

            case "Radio3":
                TextLabel.text = "Press Enter again to close the radio";
                AdvanceCondition = TutorialConditions.Enter;
                advanceText = "Enter";
                break;

            case "Conclusion0":
                TextLabel.text = "Congratulations fisherman.";
                AdvanceCondition = TutorialConditions.SpaceBar;
                advanceText = "Space";
                break;

            case "Conclusion1":
                TextLabel.text = "You have now learned the basics of fishing!";
                AdvanceCondition = TutorialConditions.SpaceBar;
                advanceText = "Space";
                break;

            case "Conclusion2":
                TextLabel.text = "This is where I leave you on your own";
                AdvanceCondition = TutorialConditions.SpaceBar;
                advanceText = "Space";
                break;

            case "Conclusion3":
                TextLabel.text = "But dont worry, you can always come talk to me at the shop whenever you want!";
                AdvanceCondition = TutorialConditions.SpaceBar;
                advanceText = "Space";
                break;

            case "Conclusion4":
                TextLabel.text = "Now do good fishing!";
                AdvanceCondition = TutorialConditions.SpaceBar;
                advanceText = "Space";
                break;

            case "End":
                UI.enabled = false;
                PlayerUI.enabled = true;
                break;
        }

        if (CurrentStep != "End")
        {
            TypeWrite(TextLabel.text);
            AdvanceLabel.text = advanceText;
            PlayerUI.enabled = false;
        }
    }
}

public enum TutorialConditions
{
    SpaceBar,
    Click,
    EquipRod,
    E,
    Waited,
    TAB,
    ClickFish,
    ClickInventory,
    Booth,
    BoothClose,
    Enter,
    Shore
}