using System.Text;
using UnityEngine;
using UnityEngine.UI;

namespace FarmLab
{
    public sealed class CraftingUI : MonoBehaviour
    {
        public InventoryUI inventoryUI;
        public GameObject panel;
        public Button[] recipeButtons;
        public Image[] recipeIcons;
        public Text[] recipeLabels;
        public Text ingredientsText, reasonText;
        public Button craftButton;
        public Button previousPage,nextPage;
        public Text pageLabel;
        public int Page {get;private set;}
        public float closeDistance = 3.5f;
        public CraftingStation Current { get; private set; }
        public bool IsOpen => panel.activeSelf;
        public int SelectedIndex { get; private set; }
        void Awake()
        {
            if (inventoryUI == null || panel == null || ingredientsText == null || reasonText == null || craftButton == null ||
                recipeButtons == null || recipeIcons == null || recipeLabels == null || recipeButtons.Length != 4 || recipeIcons.Length != 4 || recipeLabels.Length != 4 || closeDistance <= 0)
                throw new System.InvalidOperationException("CraftingUI: assign inventory, panel, four recipe rows, details, Craft button and positive distance.");
            for (int i = 0; i < recipeButtons.Length; i++)
            { int index = i; recipeButtons[i].onClick.AddListener(() => SelectRecipe(Page*4+index)); }
            craftButton.onClick.AddListener(CraftSelected);
            if(previousPage!=null)previousPage.onClick.AddListener(()=>SelectRecipe(Mathf.Max(0,(Page-1)*4)));
            if(nextPage!=null)nextPage.onClick.AddListener(()=>SelectRecipe(Mathf.Min(Current.recipes.Length-1,(Page+1)*4)));
        }
        void Update()
        {
            if (IsOpen && (Current == null || !Current.isActiveAndEnabled ||
                ((Vector2)(inventoryUI.inventory.transform.position - Current.transform.position)).sqrMagnitude > closeDistance * closeDistance)) Close();
        }
        public void Open(CraftingStation station)
        {
            Close(); inventoryUI.SetOpen(true); Current = station; SelectedIndex = 0;Page=0;
            panel.SetActive(true); inventoryUI.inventory.OnChanged += Refresh; Refresh();
        }
        public void Close()
        {
            if (!IsOpen) return;
            inventoryUI.inventory.OnChanged -= Refresh; panel.SetActive(false); Current = null;
            inventoryUI.SetOpen(false);
        }
        void OnDisable() { if (panel != null) Close(); }
        public void SelectRecipe(int index)
        { if (!IsOpen || index < 0 || index >= Current.recipes.Length) return; SelectedIndex = index;Page=index/4; Refresh(); }
        void CraftSelected()
        {
            if (!IsOpen) return;
            var recipe = Current.recipes[SelectedIndex];
            if (Current.TryCraft(recipe)) reasonText.text = "Crafted " + recipe.result.displayName + " x" + recipe.resultCount;
        }
        public void Refresh()
        {
            for (int i = 0; i < recipeButtons.Length; i++)
            {
                int index=Page*4+i;recipeButtons[i].gameObject.SetActive(index<Current.recipes.Length);if(index>=Current.recipes.Length)continue;
                var recipe = Current.recipes[index]; recipeIcons[i].sprite = recipe.result.icon;
                recipeLabels[i].text = recipe.displayName + "  x" + recipe.resultCount;
                recipeButtons[i].GetComponent<Image>().color = index == SelectedIndex ? new Color(.3f,.4f,.3f) : new Color(.15f,.22f,.22f);
            }
            if(pageLabel!=null){pageLabel.text=(Page+1)+" / "+((Current.recipes.Length+3)/4);previousPage.interactable=Page>0;nextPage.interactable=(Page+1)*4<Current.recipes.Length;}
            var selected = Current.recipes[SelectedIndex]; var text = new StringBuilder("MATERIALS\n");
            foreach (var ingredient in selected.ingredients)
            {
                int owned = 0;
                for (int i = 0; i < PlayerInventory.Capacity; i++)
                { var slot = inventoryUI.inventory.GetSlot(i); if (slot.Item == ingredient.item) owned += slot.Count; }
                text.AppendLine(ingredient.item.displayName + "  " + owned + " / " + ingredient.amount);
            }
            ingredientsText.text = text.ToString();
            craftButton.interactable = Current.CanCraft(selected, out string reason); reasonText.text = reason;
        }
    }
}
