using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using System;
using System.Collections;
using System.Threading.Tasks;

public enum SfxType { Bounce, Powerup, LoseLife, Click }
public enum PowerupType { DoubleScore, SlowTime, Shield }

public class GameManager : MonoBehaviour
{
    [Header("UI")]
    [SerializeField] Text scoreText;
    [SerializeField] Text livesText;
    [SerializeField] GameObject gameOverPanel;
    [SerializeField] Button adReviveButton;
    [SerializeField] Button iapButton;
    [SerializeField] Button restartButton;
    [SerializeField] Button menuButton;
    [SerializeField] Text highScoreText; // NEW: Text to show the high score on the game over panel.
    [SerializeField] GameObject newHighScoreCelebration; // NEW: An object (like text or an image) to show when a new record is set.

    [Header("Gameplay")]
    [SerializeField] int startingLives = 3;
    [SerializeField] Rigidbody2D ballRb;
    [SerializeField] SpriteRenderer ballSprite;
    [SerializeField] Image CourtSprite;
    [SerializeField] Sprite footballSprite;
    [SerializeField] Sprite basketballSprite;
    [SerializeField] Sprite tennisSprite;
    [SerializeField] Sprite footballCourtSprite;
    [SerializeField] Sprite basketballCourtSprite;
    [SerializeField] Sprite tennisCourtSprite;
    [SerializeField] GameObject dropEffectPrefab;

    [Header("Effects & Rewards")] // NEW: Section for new gameplay elements
    [SerializeField] GameObject comboEffectPrefab; // NEW: Particle effect for a successful combo.
    [SerializeField] int comboThreshold = 5; // NEW: How many juggles are needed for a combo reward.

    [Header("Difficulty")]
    [SerializeField] float gravityBase = 1.5f;
    [SerializeField] float gravityPer10Score = 0.15f;

    [Header("Audio")]
    [SerializeField] AudioSource sfxSource;
    [SerializeField] AudioSource musicSource;
    [SerializeField] AudioClip sfxBounce;
    [SerializeField] AudioClip sfxPower;
    [SerializeField] AudioClip sfxLoseLife;
    [SerializeField] AudioClip sfxClick;
    [SerializeField] AudioClip musicStage1;
    [SerializeField] AudioClip musicStage2;
    [SerializeField] AudioClip musicStage3;
    [SerializeField] AudioClip premiumMusic;
    [SerializeField] AdiveryAdsManager AdiveryAdsManager;

    public int Score { get; private set; }
    public int Lives { get; private set; }
    bool doubleScore;
    bool shield;

    // NEW: Variables for combo and high score tracking
    private int comboCount;
    private int highScore;
[Header("Start & IAP")]
[SerializeField] Button startButton;
[Header("IAP Buttons")]
[SerializeField] Button buyLivesBtn;
[SerializeField] Button buyFootballSkinBtn;
[SerializeField] Button buyBasketballSkinBtn;
[SerializeField] Button buyTennisSkinBtn;

// State
bool hasStarted = false;

    public const string SKU_BALL_FOOTBALL = "ball_football";
public const string SKU_BALL_BASKETBALL = "ball_basketball";
public const string SKU_BALL_TENNIS = "ball_tennis";
    public const string SKU_LIVES_PACK = "lives_pack_5";
[Header("Secret")]
[SerializeField] Button secretButton; // یک UI نامرئی زیر امتیاز
[SerializeField] int secretTapNeeded = 3;
[SerializeField] int secretScoreCap = 60;
int secretTapCount = 0;
bool secretModeActive = false;

void Start()
{
    Lives = startingLives;
    Score = 0;
    comboCount = 0;

    highScore = PlayerPrefs.GetInt("HighScore", 0);
    UpdateHUD();

    ballSprite.sprite = footballSprite;
    CourtSprite.sprite = footballCourtSprite;


    if (musicStage1 != null)
    {
        musicSource.clip = musicStage1;
        musicSource.loop = true;
        musicSource.Play();
    }

    UpdateGravity();
if (secretButton) secretButton.onClick.AddListener(OnSecretButtonClick);

    if (adReviveButton) adReviveButton.onClick.AddListener(ReviveWithAd);
    if (iapButton) iapButton.onClick.AddListener(BuyIAP);
    if (restartButton) restartButton.onClick.AddListener(RestartGame);
   // if (menuButton) menuButton.onClick.AddListener(GoToMenu);
    if (startButton) startButton.onClick.AddListener(BeginGame);
    // if (buyLivesButton) buyLivesButton.onClick.AddListener(BuyLivesPack); // اختیاری
if (buyLivesBtn)           buyLivesBtn.onClick.AddListener(OnBuyLivesClicked);
if (buyFootballSkinBtn)    buyFootballSkinBtn.onClick.AddListener(OnBuyFootballSkinClicked);
if (buyBasketballSkinBtn)  buyBasketballSkinBtn.onClick.AddListener(OnBuyBasketballSkinClicked);
if (buyTennisSkinBtn)      buyTennisSkinBtn.onClick.AddListener(OnBuyTennisSkinClicked);

    gameOverPanel.SetActive(true);
    if (newHighScoreCelebration != null) newHighScoreCelebration.SetActive(false);

    Time.timeScale = 0f;
    hasStarted = false;
    ballRb.gameObject.SetActive(false);

    ApplyOwnedBallSkinOnStart();
}

public async void OnBuyLivesClicked()            => await SafePurchaseConsumable(buyLivesBtn, SKU_LIVES_PACK, addLives: 5);
public async void OnBuyFootballSkinClicked()     => await SafePurchaseNonConsumable(buyFootballSkinBtn, SKU_BALL_FOOTBALL);
public async void OnBuyBasketballSkinClicked()   => await SafePurchaseNonConsumable(buyBasketballSkinBtn, SKU_BALL_BASKETBALL);
public async void OnBuyTennisSkinClicked()       => await SafePurchaseNonConsumable(buyTennisSkinBtn, SKU_BALL_TENNIS);

async Task SafePurchaseConsumable(Button btn, string sku, int addLives = 0)
{
    if (PurchaseManager.Instance == null) { Debug.LogWarning("PurchaseManager not ready"); return; }
    try
    {
        if (btn) btn.interactable = false;
        bool ok = await PurchaseManager.Instance.OnPurchase(sku, consume: true);
        if (ok)
        {
            if (addLives > 0) { Lives += addLives; UpdateHUD(); }
            PlaySfx(SfxType.Powerup);
            Debug.Log($"✅ Consumable purchased: {sku} (+{addLives} lives)");
        }
    }
    catch (System.Exception e) { Debug.LogException(e); }
    finally { if (btn) btn.interactable = true; }
}
async Task SafePurchaseNonConsumable(Button btn, string sku)
{
    if (PurchaseManager.Instance == null) { Debug.LogWarning("PurchaseManager not ready"); return; }
    try
    {
        if (btn) btn.interactable = false;
        bool ok = await PurchaseManager.Instance.OnPurchase(sku, consume: false); // 👈 مصرف نشه
        if (ok)
        {
            GrantOwnership(sku);    // ذخیره در PlayerPrefs
            SetBallSkin(sku);       // اعمال ظاهر
            PlaySfx(SfxType.Powerup);
            Debug.Log($"✅ Non-consumable purchased: {sku}");
        }
    }
    catch (System.Exception e) { Debug.LogException(e); }
    finally { if (btn) btn.interactable = true; }
}

    private void OnSecretButtonClick()
    {
    if (!hasStarted || Time.timeScale == 0f) return;

    secretTapCount++;
    if (secretTapCount >= secretTapNeeded && !secretModeActive)
    {
        secretModeActive = true;
        Debug.Log($"🕵️ Secret mode ON (cap {secretScoreCap})");
    }    }

    void ApplyOwnedBallSkinOnStart()
{
    // اینجا فعلا از PlayerPrefs استفاده می‌کنیم. 
    // اگر Unity IAP استفاده می‌کنی، جایگزین کن با چک کردن Product.receipt.
    if (IsOwned(SKU_BALL_TENNIS))
        SetBallSkin(SKU_BALL_TENNIS);
    else if (IsOwned(SKU_BALL_BASKETBALL))
        SetBallSkin(SKU_BALL_BASKETBALL);
    else if (IsOwned(SKU_BALL_FOOTBALL))
        SetBallSkin(SKU_BALL_FOOTBALL);
    // در غیر اینصورت، همان پیش‌فرض football.
}

bool IsOwned(string sku)
{
    return PlayerPrefs.GetInt($"OWNED_{sku}", 0) == 1;
}

public void GrantOwnership(string sku)
{
    PlayerPrefs.SetInt($"OWNED_{sku}", 1);
    PlayerPrefs.Save();
}

void SetBallSkin(string sku)
{
    switch (sku)
    {
        case SKU_BALL_FOOTBALL:
            ballSprite.sprite = footballSprite;
            CourtSprite.sprite = footballCourtSprite;
            break;
        case SKU_BALL_BASKETBALL:
            ballSprite.sprite = basketballSprite;
            CourtSprite.sprite = basketballCourtSprite;
            break;
        case SKU_BALL_TENNIS:
            ballSprite.sprite = tennisSprite;
            CourtSprite.sprite = tennisCourtSprite;
            break;
    }
}
    void BuyLivesPack()
    {
        OnLivesPackPurchased(true);
    }
public void ReviveWithAd()
{
    AdiveryAdsManager.Instance.ShowRewarded(() =>
    {
        Time.timeScale = 1f;
        Lives = 2; // قبلا 1 بود؛ الان 2 جان بده
        UpdateHUD();
        gameOverPanel.SetActive(false);

        ballRb.gameObject.SetActive(false);
        StartCoroutine(CoRespawnBall());
    });
}

void OnLivesPackPurchased(bool success)
{
    if (!success) return;
    Lives += 5; // یا هر عددی
    UpdateHUD();
    PlaySfx(SfxType.Powerup);
    Debug.Log("✅ Lives pack purchased: +5 lives");
}
    private void BeginGame()
    {
           if (hasStarted) return;
    hasStarted = true;

    gameOverPanel.SetActive(false);
    Time.timeScale = 1f;

    // اسپاون توپ
    ballRb.transform.position = new Vector2(0f, 4.5f);
    ballRb.linearVelocity = Vector2.zero;
    ballRb.gameObject.SetActive(true);
    ballRb.AddForce(Vector2.up * 6f, ForceMode2D.Impulse);
    }

    // Called by BallController when player bounces correctly
    public void OnSuccessfulJuggle()
    {
        Score += doubleScore ? 2 : 1;
        comboCount++; // NEW: Increase combo counter.

        // NEW: Check if the player has reached the combo threshold.
        if (comboCount >= comboThreshold)
        {
            comboCount = 0; // Reset for the next combo.
            Lives++; // Award an extra life!

            // Play the particle effect at the ball's position.
            if (comboEffectPrefab != null)
            {
                Instantiate(comboEffectPrefab, ballRb.transform.position, Quaternion.identity);
            }
        }

        UpdateHUD();
        UpdateGravity();
        HandleMilestones();
if (secretModeActive && Score >= secretScoreCap)
{
    secretModeActive = false;
    Debug.Log("🕵️ Secret mode OFF (cap reached)");
}
    }
    public async void BuyLivesViaIAP()
    {
        if (PurchaseManager.Instance == null)
        {
            Debug.LogWarning("PurchaseManager not ready!");
            return;
        }

        bool ok = await PurchaseManager.Instance.OnPurchase(SKU_LIVES_PACK);
        if (ok)
        {
            Lives += 5;            // هرچندتا که در محصول تعریف کردی
            UpdateHUD();
            PlaySfx(SfxType.Powerup);
            Debug.Log("✅ Lives pack purchased: +5 lives");
        }
    }
public async void BuyBallSkinFootball()
{
    await BuyBallSkinViaIAP(SKU_BALL_FOOTBALL);
}
public async void BuyBallSkinBasketball()
{
    await BuyBallSkinViaIAP(SKU_BALL_BASKETBALL);
}
    public async void BuyBallSkinTennis()
    {
        await BuyBallSkinViaIAP(SKU_BALL_TENNIS);
    }
async Task BuyBallSkinViaIAP(string sku)
{
    if (PurchaseManager.Instance == null)
    {
        Debug.LogWarning("PurchaseManager not ready!");
        return;
    }

    bool ok = await PurchaseManager.Instance.OnPurchase(sku);
    if (ok)
    {
        GrantOwnership(sku);   // ذخیره مالکیت در PlayerPrefs
        SetBallSkin(sku);      // اعمال اسکین
        PlaySfx(SfxType.Powerup);
        Debug.Log($"✅ Skin purchased: {sku}");
    }
}

    // Called when ball hits the floor
    public void OnBallDropped()
    {
        comboCount = 0; // NEW: Reset the combo count when the ball is dropped.
        if (secretModeActive && Score < secretScoreCap)
        {
            ballRb.gameObject.SetActive(false);
            StartCoroutine(CoRespawnBall());
            return;
        }
        if (shield)
        {
            shield = false;
            PlaySfx(SfxType.LoseLife);
            return;
        }

        if (CheatManager.Instance != null && CheatManager.Instance.CheatActive)
        {
            return;
        }

        Lives--;
        PlaySfx(SfxType.LoseLife);
        UpdateHUD();

        SpawnDropEffect(ballRb.position);

        if (Lives <= 0)
        {
            Time.timeScale = 0f;
            CheckForHighScore(); // NEW: Check and update the high score before showing the panel.
            gameOverPanel.SetActive(true);
            if (secretModeActive && Score >= secretScoreCap) secretModeActive = false;

        }
        else
        {
            ballRb.gameObject.SetActive(false);
            StartCoroutine(CoRespawnBall());
        }
    }

    // NEW: This method checks the score and updates the high score if needed.
    void CheckForHighScore()
    {
        if (Score > highScore)
        {
            highScore = Score;
            PlayerPrefs.SetInt("HighScore", highScore); // Save the new high score.
            PlayerPrefs.Save(); // Ensure it's written to disk.
            
            // Update the UI text to show it's a new record.
            highScoreText.text = $"New Record: {highScore}!";
            
            // Show the celebration object!
            if (newHighScoreCelebration != null) newHighScoreCelebration.SetActive(true);
        }
        else
        {
            // Just display the existing record.
            highScoreText.text = $"Record: {highScore}";
        }
    }


    IEnumerator CoRespawnBall()
    {
        yield return new WaitForSeconds(1f);
        float x = UnityEngine.Random.Range(-3f, 3f);
        ballRb.transform.position = new Vector2(x, 4.5f);
        ballRb.linearVelocity = Vector2.zero;
        ballRb.AddForce(Vector2.up * 6f, ForceMode2D.Impulse);
        ballRb.gameObject.SetActive(true);
    }

    void SpawnDropEffect(Vector2 pos)
    {
        if (dropEffectPrefab != null)
            Instantiate(dropEffectPrefab, pos, Quaternion.identity);
    }

    void UpdateHUD()
    {
        scoreText.text = Score.ToString();
        livesText.text = $"x{Lives}";
    }

    void UpdateGravity()
    {
        float g = gravityBase + (Score / 10) * gravityPer10Score;
        Physics2D.gravity = new Vector2(0, -9.81f * g);
    }

    void HandleMilestones()
    {
        if (Score == 20)
        {
            ballSprite.sprite = basketballSprite;
            CourtSprite.sprite = basketballCourtSprite;
        }
        else if (Score == 40)
        {
            ballSprite.sprite = tennisSprite;
            CourtSprite.sprite = tennisCourtSprite;
        }
    }

    public void ApplyPowerup(PowerupType type, float duration)
    {
        switch (type)
        {
            case PowerupType.DoubleScore:
                StartCoroutine(CoTimedFlag(duration, v => doubleScore = v));
                break;
            case PowerupType.SlowTime:
                StartCoroutine(CoSlowTime(duration));
                break;
            case PowerupType.Shield:
                StartCoroutine(CoTimedFlag(duration, v => shield = v));
                break;
        }
        PlaySfx(SfxType.Powerup);
    }

    IEnumerator CoTimedFlag(float duration, Action<bool> setFlag)
    {
        setFlag(true);
        yield return new WaitForSeconds(duration);
        setFlag(false);
    }

    IEnumerator CoSlowTime(float duration)
    {
        Time.timeScale = 0.6f;
        yield return new WaitForSecondsRealtime(duration);
        Time.timeScale = 1f;
    }

    public void PlaySfx(SfxType t)
    {
        var clip = t switch
        {
            SfxType.Bounce => sfxBounce,
            SfxType.Powerup => sfxPower,
            SfxType.LoseLife => sfxLoseLife,
            _ => sfxClick
        };
        if (clip != null) { sfxSource.PlayOneShot(clip); }
    }

    // ========== GAME OVER MENU BUTTONS ==========

    [SerializeField]
    GameObject ShopPanel;
    void BuyIAP()
    {
        // Debug.Log("TODO: Trigger Unity IAP purchase here...");
        ShopPanel.SetActive(true);
        SwapMusic(premiumMusic);
    }

    void RestartGame()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    void GoToMenu()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }
    
    public void SwapMusic(AudioClip clip)
    {
        if (clip == null) return;
        musicSource.Stop();
        musicSource.clip = clip;
        musicSource.loop = true;
        musicSource.Play();
        Debug.Log("🎵 Music swapped to premium track!");
    }
}