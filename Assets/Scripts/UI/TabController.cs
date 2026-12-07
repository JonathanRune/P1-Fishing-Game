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
        for (int i = 0; i < pages.Length; i++)
        {
            tabImages[i].color = Color.white;
            pages[i].SetActive(false);
        }
        pages[tabNo].SetActive(true);
        tabImages[tabNo].color = tabImages[tabNo].color = new Color32(200, 200, 200, 255);

        if(tabNo == 1)
        {
            TutorialManager.AdvanceTutorial(TutorialConditions.ClickInventory);
        }
    }
}
