using UnityEngine;
using TMPro;

public class GameManager : MonoBehaviour
{
    public BoardManager board;

    [Header("Economy")]
    public int coins = 0;

    [Header("UI")]
    public TMP_Text coinText;

    [Header("Juice - Camera Shake")]
    public Camera mainCamera;
    public float shakeDuration = 0.08f;
    public float shakeMagnitude = 0.10f;
    private Vector3 _camOriginalPos;
    private Coroutine _shakeRoutine;

    [Header("Juice - SFX")]
    public AudioSource sfxSource;
    public AudioClip dropClip;
    public AudioClip mergeClip;

    [Header("Juice - VFX")]
    public ParticleSystem mergeBurstPrefab;

    void Start()
    {
        if (mainCamera == null) mainCamera = Camera.main;
        if (mainCamera != null) _camOriginalPos = mainCamera.transform.position;

        UpdateCoinUI();
    }

    public void Drop()
    {
        if (board == null)
        {
            Debug.LogError("GameManager: Board not assigned!");
            return;
        }

        board.TrySpawnRandomItem(); // free forever

        PlaySFX(dropClip, 0.9f);
    }

    public void AddCoins(int amount)
    {
        coins += amount;
        UpdateCoinUI();
    }

    void UpdateCoinUI()
    {
        if (coinText != null)
            coinText.text = $"Coins: {coins}";
    }

    public void Shake()
    {
        if (mainCamera == null) return;

        if (_shakeRoutine != null) StopCoroutine(_shakeRoutine);
        _shakeRoutine = StartCoroutine(ShakeRoutine());
    }

    System.Collections.IEnumerator ShakeRoutine()
    {
        float t = 0f;
        _camOriginalPos = mainCamera.transform.position;

        while (t < shakeDuration)
        {
            t += Time.deltaTime;
            float x = Random.Range(-1f, 1f) * shakeMagnitude;
            float y = Random.Range(-1f, 1f) * shakeMagnitude;

            mainCamera.transform.position = _camOriginalPos + new Vector3(x, y, 0f);
            yield return null;
        }

        mainCamera.transform.position = _camOriginalPos;
        _shakeRoutine = null;
    }

    public void PlaySFX(AudioClip clip, float volume = 1f)
    {
        if (clip == null || sfxSource == null) return;
        sfxSource.PlayOneShot(clip, volume);
    }

    public void SpawnMergeBurst(Vector3 worldPos)
    {
        if (mergeBurstPrefab == null) return;

        ParticleSystem ps = Instantiate(mergeBurstPrefab, worldPos, Quaternion.identity);
        ps.Play();
        Destroy(ps.gameObject, 1.0f);
    }

    public void OnMergeFX(Vector3 worldPos)
    {
        PlaySFX(mergeClip, 1f);
        SpawnMergeBurst(worldPos);
        Shake();
    }
}
