using UnityEngine;
using UnityEngine.UI;
public class TabController : MonoBehaviour
{
    public Image[] tabImages;
    [SerializeField] public TutorialManager TutorialManager;

    public GameObject[] pages;

    void Start()
    {
        ActivateTab(0);
    }
    public void ActivateTab(int tabNo)
    {
        TutorialManager.AdvanceTutorial(TutorialConditions.TAB);
        for (int i = 0; i < pages.Length; i++)
        {
            tabImages[i].color = Color.grey;
            pages[i].SetActive(false);
        }
        pages[tabNo].SetActive(true);
        tabImages[tabNo].color = Color.white;
    }
}
