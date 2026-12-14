using System;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Bootstrap MonoBehaviour for the slot machine. It builds the complete uGUI
/// interface at runtime, which keeps the scene small while preserving clean
/// separation between symbols, randomness, payouts, reels, slotAudio, and UI.
/// </summary>
public sealed class SlotMachineGame : MonoBehaviour
{
    private const float MachineWidth = 816f;
    private const float MachineHeight = 624f;

    private readonly int[] bets = { 10, 50, 100 };
    private readonly RectTransform[] reelViewports = new RectTransform[3];

    private SlotRandom random;
    private SlotArt art;
    private SlotAudio slotAudio;
    private SlotReel[] reels;
    private Font font;

    private RectTransform machineRect;
    private RectTransform leverRect;
    private RectTransform modalRoot;
    private RectTransform modalYesRect;
    private GameObject modalNoObject;

    private Text creditsText;
    private Text betText;
    private Text winText;
    private Text freeText;
    private Text statusText;
    private Text modalKickerText;
    private Text modalTitleText;
    private Text modalDetailText;

    private Button leverButton;
    private Button spinButton;
    private Text modalPrimaryLabel;
    private Text modalSecondaryLabel;
    private Text soundLabel;
    private SpriteStateButton betDownButton;
    private SpriteStateButton betUpButton;
    private SpriteStateButton soundButton;

    private TaskCompletionSource<bool> modalCompletion;

    private int credits = 1000;
    private int lastWin;
    private int freeSpins;
    private int betIndex;
    private bool isSpinning;

    private int Bet => bets[betIndex];

    private void Awake()
    {
        random = new SlotRandom();
        art = new SlotArt();
        font = LoadFont();

        EnsureMainCamera();

        var audioObject = new GameObject("Slot Audio");
        audioObject.transform.SetParent(transform, false);
        slotAudio = new SlotAudio(audioObject.AddComponent<AudioSource>());
        gameObject.AddComponent<AudioListener>();

        BuildInterface();
        Canvas.ForceUpdateCanvases();

        reels = new[]
        {
            new SlotReel(reelViewports[0], random, art),
            new SlotReel(reelViewports[1], random, art),
            new SlotReel(reelViewports[2], random, art),
        };

        UpdateHud();
        SetStatus("Pull the lever");
    }

    private void Update()
    {
        if (modalCompletion != null)
        {
            if (Input.GetKeyDown(KeyCode.Return))
            {
                CloseModal(!modalNoObject.activeSelf);
            }
            else if (Input.GetKeyDown(KeyCode.Escape))
            {
                CloseModal(false);
            }
            return;
        }

        if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return))
        {
            OnSpinRequested();
        }
        else if (Input.GetKeyDown(KeyCode.LeftArrow))
        {
            ChangeBet(-1);
        }
        else if (Input.GetKeyDown(KeyCode.RightArrow))
        {
            ChangeBet(1);
        }
        else if (Input.GetKeyDown(KeyCode.M))
        {
            ToggleSound();
        }
    }

    private void BuildInterface()
    {
        EnsureEventSystem();

        var canvasObject = CreateGameObject(
            "Canvas",
            typeof(RectTransform),
            typeof(Canvas),
            typeof(CanvasScaler),
            typeof(GraphicRaycaster));
        var canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 0;

        var scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(800f, 960f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

        var canvasRect = (RectTransform)canvasObject.transform;
        CreateImage("Background", canvasRect, art.GetSprite("bg_gradient.png"), Color.white, false)
            .rectTransform.Stretch();

        var layout = CreateRect("Game Layout", canvasRect);
        SetAnchorBox(layout, new Vector2(0.5f, 0.5f), new Vector2(800f, 960f));

        machineRect = CreateRect("Machine", layout);
        SetAnchorBox(machineRect, new Vector2(0.45f, 0.66f), new Vector2(MachineWidth, MachineHeight));
        CreateImage("Cabinet", machineRect, art.GetSprite("slot-machine1.png"), Color.white, false)
            .rectTransform.Stretch();

        CreateReels();
        CreateMachineText();
        CreateLever();
        CreateControls(layout);
        CreatePaytable(layout);
        BuildModal(canvasRect);
    }

    private void CreateReels()
    {
        // Positions are percentages measured from the supplied cabinet artwork.
        float[] left = { 0.280637f, 0.439951f, 0.599265f };
        const float top = 0.418269f;
        const float width = 0.132353f;
        const float height = 0.288462f;

        for (int i = 0; i < 3; i++)
        {
            var viewport = CreateRect($"Reel {i}", machineRect);
            viewport.anchorMin = new Vector2(left[i], 1f - top - height);
            viewport.anchorMax = new Vector2(left[i] + width, 1f - top);
            viewport.offsetMin = Vector2.zero;
            viewport.offsetMax = Vector2.zero;

            var background = viewport.gameObject.AddComponent<Image>();
            background.color = new Color(0.91f, 0.97f, 0.98f, 0.96f);
            background.raycastTarget = false;
            viewport.gameObject.AddComponent<RectMask2D>();
            reelViewports[i] = viewport;
        }
    }

    private void CreateMachineText()
    {
        freeText = CreateText(
            "Free Spins",
            machineRect,
            string.Empty,
            28,
            TextAnchor.MiddleCenter,
            new Color(1f, 0.89f, 0.48f),
            new Vector2(0.25f, 0.61f),
            new Vector2(0.75f, 0.67f));

        statusText = CreateText(
            "Status",
            machineRect,
            "Pull the lever",
            28,
            TextAnchor.MiddleCenter,
            Color.white,
            new Vector2(0.26f, 0.216f),
            new Vector2(0.74f, 0.284f));
        statusText.fontStyle = FontStyle.Bold;

        var hud = CreateRect("Hud", machineRect);
        hud.anchorMin = new Vector2(0.24f, 0.106f);
        hud.anchorMax = new Vector2(0.76f, 0.211f);
        hud.offsetMin = Vector2.zero;
        hud.offsetMax = Vector2.zero;

        string[] labels = { "CREDITS", "BET", "WIN" };
        for (int i = 0; i < 3; i++)
        {
            float x0 = i / 3f;
            float x1 = (i + 1) / 3f;

            CreateText(
                labels[i] + " Label",
                hud,
                labels[i],
                18,
                TextAnchor.MiddleCenter,
                new Color(0.84f, 0.87f, 1f),
                new Vector2(x0 + 0.04f, 0.58f),
                new Vector2(x1 - 0.04f, 0.94f));

            var backing = CreateImage(labels[i] + " Backing", hud, null,
                new Color(0.08f, 0.06f, 0.22f, 0.9f), false).rectTransform;
            backing.anchorMin = new Vector2(x0 + 0.065f, 0.02f);
            backing.anchorMax = new Vector2(x1 - 0.065f, 0.58f);
            backing.offsetMin = backing.offsetMax = Vector2.zero;

            var value = CreateText(
                labels[i] + " Value",
                hud,
                "0",
                28,
                TextAnchor.MiddleCenter,
                new Color(1f, 0.7f, 0.28f),
                new Vector2(x0 + 0.04f, 0.04f),
                new Vector2(x1 - 0.04f, 0.52f));
            value.fontStyle = FontStyle.Bold;

            if (i == 0) creditsText = value;
            else if (i == 1) betText = value;
            else winText = value;
        }

        // Small gold markers identify the center payline on both sides of the glass.
        CreatePayMarker(new Vector2(0.256f, 0.4375f));
        CreatePayMarker(new Vector2(0.734f, 0.4375f));
    }

    private void CreatePayMarker(Vector2 normalizedPosition)
    {
        var marker = CreateImage("Pay Marker", machineRect, null, new Color(1f, 0.72f, 0.25f), false);
        marker.rectTransform.anchorMin = marker.rectTransform.anchorMax = normalizedPosition;
        marker.rectTransform.pivot = new Vector2(0.5f, 0.5f);
        marker.rectTransform.sizeDelta = new Vector2(12f, 12f);
        marker.rectTransform.localEulerAngles = new Vector3(0f, 0f, 45f);
        marker.raycastTarget = false;
    }

    private void CreateLever()
    {
        // The lever layers share the cabinet's original transparent canvas.
        CreateImage("Lever Base", machineRect, art.GetSprite("slot-machine3.png"), Color.white, false)
            .rectTransform.Stretch();
        leverRect = CreateImage("Lever Art", machineRect, art.GetSprite("slot-machine2.png"), Color.white, false)
            .rectTransform;
        leverRect.Stretch();

        var hitArea = CreateImage("Pull Lever", machineRect, null, Color.clear, false);
        hitArea.rectTransform.anchorMin = new Vector2(0.824f, 0.093f);
        hitArea.rectTransform.anchorMax = new Vector2(0.938f, 0.526f);
        hitArea.rectTransform.offsetMin = hitArea.rectTransform.offsetMax = Vector2.zero;
        hitArea.raycastTarget = true;
        leverButton = hitArea.gameObject.AddComponent<Button>();
        leverButton.navigation = new Navigation { mode = Navigation.Mode.None };
        leverButton.onClick.AddListener(OnSpinRequested);
    }

    private void CreateControls(RectTransform parent)
    {
        var root = CreateRect("Controls", parent);
        SetAnchorBox(root, new Vector2(0.5f, 0.276f), new Vector2(620f, 100f));

        betDownButton = CreateArtButton("Bet Down", root, "slot_machine_buttons-03.png",
            new Vector2(-230f, 10f), () => ChangeBet(-1));
        betUpButton = CreateArtButton("Bet Up", root, "slot_machine_buttons-04.png",
            new Vector2(-125f, 10f), () => ChangeBet(1));
        soundButton = CreateArtButton("Sound", root, "slot_machine_buttons-02.png",
            new Vector2(220f, 10f), ToggleSound);

        CreateControlLabel(root, "BET DOWN", 0.129f);
        CreateControlLabel(root, "BET UP", 0.298f);
        soundLabel = CreateControlLabel(root, "SOUND ON", 0.855f);
        spinButton = CreateLabeledButton("Spin", root, new Vector2(47f, 10f),
            new Vector2(194f, 64f), "SPIN", true, OnSpinRequested);
        CreateControlLabel(root, "SPACE TO SPIN", 0.576f);
    }

    private Text CreateControlLabel(RectTransform parent, string label, float center)
    {
        return CreateText(label, parent, label, 17, TextAnchor.MiddleCenter,
            new Color(0.86f, 0.88f, 1f), new Vector2(center - 0.08f, 0f), new Vector2(center + 0.08f, 0.23f));
    }

    private void CreatePaytable(RectTransform parent)
    {
        var plaque = CreateRect("Paytable", parent);
        SetAnchorBox(plaque, new Vector2(0.5f, 0.118f), new Vector2(610f, 194f));
        CreateImage("Plaque Art", plaque,
            art.GetRegion("slot_machine_Middle_box.png", new Rect(43f, 37f, 572f, 210f)), Color.white, false)
            .rectTransform.Stretch();

        var face = CreateImage("Paytable Face", plaque, null,
            new Color(0.07f, 0.05f, 0.19f), false).rectTransform;
        face.anchorMin = new Vector2(0.035f, 0.09f);
        face.anchorMax = new Vector2(0.965f, 0.91f);
        face.offsetMin = face.offsetMax = Vector2.zero;

        var heading = CreateText("Paytable Label", face, "CENTER LINE PAYS", 25, TextAnchor.MiddleCenter,
            new Color(1f, 0.88f, 0.63f), new Vector2(0.02f, 0.78f), new Vector2(0.98f, 1f));
        heading.fontStyle = FontStyle.Bold;
        CreateText("Payline Rule", face, "Match 3 symbols in the middle row", 17, TextAnchor.MiddleCenter,
            new Color(0.88f, 0.89f, 1f), new Vector2(0.02f, 0.65f), new Vector2(0.98f, 0.79f));

        CreatePayItem(face, SlotSymbolCatalog.Seven, "×50", -210f);
        CreatePayItem(face, SlotSymbolCatalog.Bar, "×20", -70f);
        CreatePayItem(face, SlotSymbolCatalog.Bell, "×10 + FREE SPIN", 70f);
        CreatePayItem(face, SlotSymbolCatalog.Cherry, "×5", 210f);

        var bonus = CreateImage("Cherry Bonus", face, null, new Color(0.25f, 0.15f, 0.37f), false)
            .rectTransform;
        bonus.anchorMin = new Vector2(0.04f, 0.035f);
        bonus.anchorMax = new Vector2(0.96f, 0.25f);
        bonus.offsetMin = bonus.offsetMax = Vector2.zero;
        var bonusLabel = CreateText("Cherry Bonus Label", bonus, "2 cherries in the middle row pay 2× your bet",
            20, TextAnchor.MiddleCenter, new Color(1f, 0.92f, 0.76f), Vector2.zero, Vector2.one);
        bonusLabel.fontStyle = FontStyle.Bold;
    }

    private void CreatePayItem(RectTransform plaque, SlotSymbol symbol, string payout, float x)
    {
        var item = CreateRect($"Pay {symbol.Id}", plaque);
        SetAnchorBox(item, new Vector2(0.5f, 0.45f), new Vector2(138f, 65f));
        item.anchoredPosition = new Vector2(x, 0f);

        var icon = CreateImage($"{symbol.Id} Icon", item, art.GetSprite(symbol.ArtFileName), Color.white, true);
        icon.rectTransform.anchorMin = new Vector2(0.08f, 0.5f);
        icon.rectTransform.anchorMax = new Vector2(0.92f, 0.98f);
        icon.rectTransform.offsetMin = Vector2.zero;
        icon.rectTransform.offsetMax = Vector2.zero;
        icon.raycastTarget = false;

        var payoutText = CreateText(
            $"{symbol.Id} Payout",
            item,
            payout,
            20,
            TextAnchor.MiddleCenter,
            new Color(1f, 0.7f, 0.28f),
            new Vector2(0.02f, 0.03f),
            new Vector2(0.98f, 0.46f));
        payoutText.fontStyle = FontStyle.Bold;
    }

    private void BuildModal(RectTransform parent)
    {
        modalRoot = CreateRect("Modal", parent);
        modalRoot.Stretch();
        var dim = modalRoot.gameObject.AddComponent<Image>();
        dim.color = new Color(0.02f, 0.01f, 0.09f, 0.68f);
        dim.raycastTarget = true;
        modalRoot.gameObject.SetActive(false);

        var card = CreateRect("Modal Card", modalRoot);
        float popupWidth = 680f;
        float popupHeight = popupWidth * (741f / 1572f);
        SetAnchorBox(card, new Vector2(0.5f, 0.5f), new Vector2(popupWidth, popupHeight));
        var cardImage = card.gameObject.AddComponent<Image>();
        cardImage.sprite = art.GetRegion("popup.png", new Rect(79f, 72f, 1572f, 741f));
        cardImage.preserveAspect = false;
        cardImage.raycastTarget = true;

        modalKickerText = CreateText(
            "Modal Kicker",
            card,
            string.Empty,
            18,
            TextAnchor.MiddleCenter,
            new Color(0.84f, 0.86f, 1f),
            new Vector2(0.12f, 0.78f),
            new Vector2(0.88f, 0.91f));

        modalTitleText = CreateText(
            "Modal Title",
            card,
            string.Empty,
            42,
            TextAnchor.MiddleCenter,
            new Color(1f, 0.7f, 0.28f),
            new Vector2(0.08f, 0.56f),
            new Vector2(0.92f, 0.78f));
        modalTitleText.fontStyle = FontStyle.Bold;

        modalDetailText = CreateText(
            "Modal Detail",
            card,
            string.Empty,
            24,
            TextAnchor.MiddleCenter,
            Color.white,
            new Vector2(0.1f, 0.34f),
            new Vector2(0.9f, 0.55f));

        var yesButton = CreateLabeledButton("Accept", card, new Vector2(142f, -94f),
            new Vector2(246f, 58f), "DOUBLE OR NOTHING", true, () => CloseModal(true));
        var noButton = CreateLabeledButton("Decline", card, new Vector2(-142f, -94f),
            new Vector2(246f, 58f), "KEEP WIN", false, () => CloseModal(false));

        modalYesRect = (RectTransform)yesButton.transform;
        modalPrimaryLabel = yesButton.GetComponentInChildren<Text>();
        modalNoObject = noButton.gameObject;
        modalSecondaryLabel = noButton.GetComponentInChildren<Text>();
    }

    private Button CreateLabeledButton(string name, RectTransform parent, Vector2 position, Vector2 size,
        string label, bool primary, UnityEngine.Events.UnityAction onClick)
    {
        var image = CreateImage(name, parent, null,
            primary ? new Color(0.98f, 0.72f, 0.3f) : new Color(0.23f, 0.21f, 0.43f), false);
        SetAnchorBox(image.rectTransform, new Vector2(0.5f, 0.5f), size);
        image.rectTransform.anchoredPosition = position;
        image.raycastTarget = true;

        var button = image.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        button.navigation = new Navigation { mode = Navigation.Mode.None };
        button.onClick.AddListener(onClick);
        var caption = CreateText("Label", image.rectTransform, label, name == "Spin" ? 29 : 19,
            TextAnchor.MiddleCenter, primary ? new Color(0.14f, 0.08f, 0.2f) : Color.white,
            Vector2.zero, Vector2.one);
        caption.fontStyle = FontStyle.Bold;
        return button;
    }

    private SpriteStateButton CreateArtButton(
        string name,
        RectTransform parent,
        string sheet,
        Vector2 position,
        UnityEngine.Events.UnityAction onClick)
    {
        var normal = art.GetVerticalFrame(sheet, 0, 4);
        var highlighted = art.GetVerticalFrame(sheet, 1, 4);
        var pressed = art.GetVerticalFrame(sheet, 2, 4);
        var disabled = art.GetVerticalFrame(sheet, 3, 4);
        return CreateSpriteButton(name, parent, position, new Vector2(100f, 100f), onClick,
            normal, highlighted, pressed, disabled);
    }

    private SpriteStateButton CreateSpriteButton(
        string name,
        RectTransform parent,
        Vector2 position,
        Vector2 size,
        UnityEngine.Events.UnityAction onClick,
        Sprite normal,
        Sprite highlighted,
        Sprite pressed,
        Sprite disabled)
    {
        var rect = CreateRect(name, parent);
        SetAnchorBox(rect, new Vector2(0.5f, 0.5f), size);
        rect.anchoredPosition = position;

        var image = rect.gameObject.AddComponent<Image>();
        image.sprite = normal;
        image.preserveAspect = true;
        image.raycastTarget = true;

        var button = rect.gameObject.AddComponent<Button>();
        NeutralizeButtonColors(button);
        button.navigation = new Navigation { mode = Navigation.Mode.None };
        button.onClick.AddListener(onClick);

        var feedback = rect.gameObject.AddComponent<SpriteStateButton>();
        feedback.Configure(normal, highlighted, pressed, disabled);
        return feedback;
    }

    private async Task<bool> ShowModalAsync(string kicker, string title, string detail, bool acknowledge, bool refill = false)
    {
        modalCompletion = new TaskCompletionSource<bool>();
        modalKickerText.text = kicker;
        modalTitleText.text = title;
        modalDetailText.text = detail;

        bool showNo = !acknowledge;
        modalNoObject.SetActive(showNo);
        modalYesRect.anchoredPosition = new Vector2(showNo ? 142f : 0f, -94f);
        modalPrimaryLabel.text = acknowledge ? "CONTINUE" : refill ? "REFILL CREDITS" : "DOUBLE OR NOTHING";
        modalSecondaryLabel.text = refill ? "CANCEL" : "KEEP WIN";
        modalRoot.gameObject.SetActive(true);

        var completion = modalCompletion;
        return await completion.Task;
    }

    private void CloseModal(bool accepted)
    {
        if (modalCompletion == null)
        {
            return;
        }

        modalRoot.gameObject.SetActive(false);
        var completion = modalCompletion;
        modalCompletion = null;
        completion.TrySetResult(accepted);
    }

    private void OnSpinRequested()
    {
        SpinFromUserAsync();
    }

    private async void SpinFromUserAsync()
    {
        try
        {
            await SpinAsync();
        }
        catch (Exception exception)
        {
            Debug.LogException(exception);
            isSpinning = false;
            UpdateHud();
        }
    }

    private async Task SpinAsync()
    {
        if (isSpinning || modalCompletion != null)
        {
            return;
        }

        bool freeSpin = freeSpins > 0;
        if (!freeSpin && credits < bets[0])
        {
            bool refill = await ShowModalAsync(
                "PLAY CREDITS",
                "OUT OF CREDITS",
                "Add 1000 credits and keep playing?",
                false, refill: true);
            if (refill)
            {
                credits = 1000;
                lastWin = 0;
                UpdateHud();
                SetStatus("Credits added");
            }
            return;
        }

        if (!freeSpin && credits < Bet)
        {
            SetStatus("Lower the bet");
            return;
        }

        isSpinning = true;
        lastWin = 0;
        if (freeSpin)
        {
            freeSpins--;
        }
        else
        {
            credits -= Bet;
        }

        foreach (var reel in reels)
        {
            reel.SetPaylineHighlight(false);
        }

        UpdateHud();
        SetStatus(freeSpin ? "Free spin" : "Spinning");
        slotAudio.Lever();
        _ = AnimateLeverAsync();

        // Outcomes are selected before animation so motion never affects fairness.
        var targets = new SlotSymbol[3];
        for (int i = 0; i < targets.Length; i++)
        {
            targets[i] = random.PickWeightedSymbol();
        }

        int[] durations = { 2000, 2600, 3200 };
        bool tease = targets[0] == targets[1];
        if (tease)
        {
            durations[2] += 1200;
        }

        var spinTasks = new Task[3];
        for (int i = 0; i < 3; i++)
        {
            float duration = durations[i] / 1000f;
            Func<float, float> ease = tease && i == 2 ? (Func<float, float>)ReelEasing.Anticipate : ReelEasing.Standard;
            spinTasks[i] = SpinOneAsync(reels[i], targets[i], duration, ease);
        }

        await Task.WhenAll(spinTasks);

        var outcome = PayoutEvaluator.Evaluate(targets, Bet);
        if (outcome.FreeSpinsAwarded > 0)
        {
            freeSpins += outcome.FreeSpinsAwarded;
        }

        if (outcome.IsWin)
        {
            credits += outcome.Payout;
            lastWin = outcome.Payout;
            foreach (var reel in reels)
            {
                reel.SetPaylineHighlight(true);
            }

            slotAudio.Win(outcome.IsJackpot);
            string bonus = outcome.FreeSpinsAwarded > 0 ? "  ·  FREE SPIN" : string.Empty;
            SetStatus($"{outcome.Title}  +{outcome.Payout}{bonus}");
            UpdateHud();
            await OfferGambleAsync(outcome);
        }
        else
        {
            slotAudio.Lose();
            SetStatus("No win");
        }

        isSpinning = false;
        UpdateHud();

        if (freeSpins > 0)
        {
            await WaitForAnimationAsync(0.65f);
            await SpinAsync();
        }
    }

    private async Task SpinOneAsync(SlotReel reel, SlotSymbol target, float duration, Func<float, float> ease)
    {
        await reel.SpinToAsync(target, duration, ease, slotAudio);
        slotAudio.ReelStop();
    }

    // Frame-based delays also run on Unity WebGL's single main thread.
    private static async Task WaitForAnimationAsync(float seconds)
    {
        float endTime = Time.realtimeSinceStartup + seconds;
        while (Time.realtimeSinceStartup < endTime)
        {
            await Task.Yield();
        }
    }

    private async Task AnimateLeverAsync()
    {
        leverRect.anchoredPosition = new Vector2(0f, -30f);
        await WaitForAnimationAsync(0.12f);
        if (leverRect != null)
        {
            leverRect.anchoredPosition = Vector2.zero;
        }
    }

    private async Task OfferGambleAsync(SlotSpinOutcome outcome)
    {
        int stake = outcome.Payout;

        // A win may be doubled up to five times, matching the classic bonus loop.
        for (int round = 0; round < 5; round++)
        {
            bool risk = await ShowModalAsync(
                outcome.IsJackpot ? "JACKPOT" : "WINNER",
                round == 0 ? outcome.Title : "DOUBLED",
                $"+{stake} credits. Double or nothing?",
                false);
            if (!risk)
            {
                return;
            }

            if (!random.Chance(0.5f))
            {
                credits -= stake;
                lastWin = 0;
                foreach (var reel in reels)
                {
                    reel.SetPaylineHighlight(false);
                }
                UpdateHud();
                SetStatus("Gamble lost");
                slotAudio.Lose();
                await ShowModalAsync("GAMBLE", "NO LUCK", "The win was lost.", true);
                return;
            }

            credits += stake;
            stake *= 2;
            lastWin = stake;
            UpdateHud();
            SetStatus($"Doubled to {stake}");
            await WaitForAnimationAsync(0.18f);
        }
    }

    private void ChangeBet(int direction)
    {
        if (isSpinning || modalCompletion != null)
        {
            return;
        }

        betIndex = (betIndex + direction + bets.Length) % bets.Length;
        UpdateHud();
        SetStatus($"Bet {Bet}");
    }

    private void ToggleSound()
    {
        slotAudio.ToggleMute();
        soundLabel.text = slotAudio.Muted ? "SOUND OFF" : "SOUND ON";
    }

    private void SetStatus(string value)
    {
        statusText.text = value;
    }

    private void UpdateHud()
    {
        creditsText.text = credits.ToString();
        betText.text = Bet.ToString();
        winText.text = lastWin.ToString();
        freeText.text = freeSpins > 0 ? $"FREE SPINS {freeSpins}" : string.Empty;

        bool interactable = !isSpinning && modalCompletion == null;
        betDownButton.SetInteractable(interactable);
        betUpButton.SetInteractable(interactable);
        leverButton.interactable = interactable;
        spinButton.interactable = interactable;
    }

    private void EnsureEventSystem()
    {
        if (FindObjectOfType<EventSystem>() != null)
        {
            return;
        }

        var eventSystemObject = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
        eventSystemObject.transform.SetParent(transform, false);
    }

    private void EnsureMainCamera()
    {
        if (Camera.main != null)
        {
            return;
        }

        var cameraObject = new GameObject("Main Camera", typeof(Camera));
        var camera = cameraObject.GetComponent<Camera>();
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(0.08f, 0.03f, 0.18f, 1f);
        camera.cullingMask = -1;
        cameraObject.tag = "MainCamera";
    }

    private Text CreateText(
        string name,
        RectTransform parent,
        string value,
        int fontSize,
        TextAnchor alignment,
        Color color,
        Vector2 anchorMin,
        Vector2 anchorMax)
    {
        var rect = CreateRect(name, parent);
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        var text = rect.gameObject.AddComponent<Text>();
        text.font = font;
        text.text = value;
        text.fontSize = fontSize;
        text.fontStyle = FontStyle.Normal;
        text.alignment = alignment;
        text.color = color;
        text.horizontalOverflow = HorizontalWrapMode.Overflow;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        text.raycastTarget = false;
        return text;
    }

    private Image CreateImage(
        string name,
        RectTransform parent,
        Sprite sprite,
        Color color,
        bool preserveAspect)
    {
        var rect = CreateRect(name, parent);
        var image = rect.gameObject.AddComponent<Image>();
        image.sprite = sprite;
        image.color = color;
        image.preserveAspect = preserveAspect;
        image.raycastTarget = false;
        return image;
    }

    private RectTransform CreateRect(string name, RectTransform parent)
    {
        var gameObject = new GameObject(name, typeof(RectTransform));
        var rect = (RectTransform)gameObject.transform;
        rect.SetParent(parent, false);
        return rect;
    }

    private GameObject CreateGameObject(string name, params Type[] components)
    {
        return new GameObject(name, components);
    }

    private static void SetAnchorBox(RectTransform rect, Vector2 anchor, Vector2 size)
    {
        rect.anchorMin = anchor;
        rect.anchorMax = anchor;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = Vector2.zero;
        rect.sizeDelta = size;
    }

    private static void NeutralizeButtonColors(Button button)
    {
        var colors = button.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = Color.white;
        colors.pressedColor = Color.white;
        colors.selectedColor = Color.white;
        colors.disabledColor = new Color(1f, 1f, 1f, 0.45f);
        button.colors = colors;
    }

    private static Font LoadFont()
    {
        Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (font == null)
        {
            font = Resources.GetBuiltinResource<Font>("Arial.ttf");
        }
        return font != null ? font : Font.CreateDynamicFontFromOSFont("Arial", 32);
    }
}
