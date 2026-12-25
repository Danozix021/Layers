using Layers.Economy;
using UnityEngine;
using UnityEngine.UIElements;

namespace Layers.UI
{
    /// <summary>
    /// Shows the wallet balance in a Label of this object's UI Document.
    /// The layout and style live in the UXML/USS files; this only binds the number.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public class MoneyLabel : MonoBehaviour
    {
        [Tooltip("Wallet whose balance is shown.")]
        [SerializeField] private Wallet wallet;

        [Tooltip("Name of the Label element in the UXML that shows the balance.")]
        [SerializeField] private string labelName = "money-label";

        [Tooltip("How the balance is written. {0} is the balance, for example \"{0:N0}\" or \"${0:N0}\".")]
        [SerializeField] private string format = "{0:N0}";

        private UIDocument document;
        private Label label;

        private void Awake() => document = GetComponent<UIDocument>();

        private void OnEnable()
        {
            if (wallet == null)
            {
                Debug.LogError("MoneyLabel has no Wallet assigned.", this);
                return;
            }

            wallet.Changed += Show;
            Show(wallet.Balance);
        }

        private void OnDisable()
        {
            if (wallet != null) wallet.Changed -= Show;
        }

        // The UI Document may build its tree after this OnEnable, so show the starting value again.
        private void Start()
        {
            if (wallet != null) Show(wallet.Balance);
        }

        private void Show(double balance)
        {
            // The document rebuilds its tree when re-enabled or edited, so look the label up again then.
            if (label == null || label.panel == null)
            {
                label = document.rootVisualElement?.Q<Label>(labelName);
                if (label == null) return;
            }

            try
            {
                label.text = string.Format(format, balance);
            }
            catch (System.FormatException)
            {
                // Happens while a format is half-typed in the Inspector; show the plain number meanwhile.
                label.text = balance.ToString("N0");
            }
        }

        private void OnValidate()
        {
            if (Application.isPlaying && document != null && wallet != null) Show(wallet.Balance);
        }
    }
}
