using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;

// =====================================================
// PLAYER CONTROLLER (VERSÃO FINAL CORRIGIDA)
// =====================================================
[RequireComponent(typeof(SpriteRenderer))]
[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(Animator))]
public class PlayerController : MonoBehaviour
{
    #region Singleton
    public static PlayerController Instance { get; private set; }
    #endregion

    #region Configurações de Movimento
    [Header("Movimento")]
    [SerializeField] private float baseSpeed = 3f;
    [SerializeField] private float runMultiplier = 1.67f;
    [SerializeField] private float acceleration = 10f;
    [SerializeField] private float deceleration = 10f;
    #endregion

    #region Vida e Renascimento
    [Header("Vida e Renascimento")]
    [SerializeField] private int vidaMaxima = 6;
    [SerializeField] private Transform pontoDeRespawn; // Arraste o objeto que marca o local de renascimento aqui
    [SerializeField] private float tempoParaRenascer = 2f; // Tempo que fica 'morto' antes de renascer
    private int vidaAtual;
    private bool invulneravel = false;
    [SerializeField] private float tempoInvulneravel = 1f;
    #endregion

    #region UI
    [Header("Interface")]
    [SerializeField] private Sprite fullHeartSprite;
    [SerializeField] private Sprite halfHeartSprite;
    [SerializeField] private Sprite emptyHeartSprite;
    [SerializeField] private List<Image> heartImages;
    [SerializeField] private GameObject damageTextPrefab;
    [SerializeField] private Transform damageTextSpawnPoint;
    #endregion

    #region Sistema de Itens / Ovos
    [Header("Sistema de Itens e Ovos")]
    [SerializeField] private float distanciaMaximaPegar = 2f;
    [SerializeField] private Transform pontoPegada;
    [SerializeField] private float forcaSoltar = 5f;
    [SerializeField] private KeyCode teclaPegarSoltar = KeyCode.X;
    [SerializeField] private string tagDosItens = "Item";
    [SerializeField] private LayerMask layerItens;
    [SerializeField] private bool mostrarRaioAlcance = true;
    [SerializeField] private Color corRaioAlcance = Color.green;

    private ItemPickup itemAtual = null;
    private bool estaCarregandoItem = false;
    private float velocidadeModificador = 1f;

    // ======> ALTERAÇÕES FEITAS AQUI PARA CORRIGIR O ERRO <======
    // Permite que outros scripts (como a Galinha) leiam qual item o jogador está carregando
    public ItemPickup CurrentItem => itemAtual;
    // Permite que outros scripts verifiquem se o jogador está carregando um item
    public bool IsCarryingItem => estaCarregandoItem;
    #endregion

    #region Componentes Internos
    private Rigidbody2D rb;
    private Animator anim;
    private SpriteRenderer spriteRenderer;
    private AudioSource audioSource;
    private Vector2 inputMovimento;
    private Vector2 velocidadeAtual;
    private bool estaCorrendo;
    public bool EstaVivo { get; private set; } = true;
    #endregion

    #region Unity Events
    public UnityEvent<float> OnVidaMudou;
    public UnityEvent OnPlayerMorreu;
    public UnityEvent OnPlayerReviveu;
    #endregion

    #region Inicialização
    private void Awake()
    {
        if (Instance == null) { Instance = this; }
        else if (Instance != this) { Destroy(gameObject); return; }

        rb = GetComponent<Rigidbody2D>();
        anim = GetComponent<Animator>();
        spriteRenderer = GetComponent<SpriteRenderer>();
        audioSource = GetComponent<AudioSource>() ?? gameObject.AddComponent<AudioSource>();
    }

    private void Start()
    {
        vidaAtual = vidaMaxima;
        AtualizarUIVida();

        if (pontoPegada == null)
        {
            GameObject p = new GameObject("PontoPegada");
            p.transform.SetParent(transform);
            p.transform.localPosition = new Vector3(0.5f, 0.5f, 0f);
            pontoPegada = p.transform;
        }
    }
    #endregion

    #region Loop Principal
    private void Update()
    {
        if (!EstaVivo) return;
        LerInput();
        ProcessarInputMovimento();
        ProcessarInputItem();
        AtualizarAnimacoes();
    }

    private void FixedUpdate()
    {
        if (!EstaVivo) return;
        MoverPlayer();
    }
    #endregion

    #region Movimento
    private void LerInput() { inputMovimento.x = Input.GetAxisRaw("Horizontal"); inputMovimento.y = Input.GetAxisRaw("Vertical"); inputMovimento.Normalize(); estaCorrendo = Input.GetKey(KeyCode.LeftShift); }
    private void ProcessarInputMovimento() { float velocidadeAlvo = baseSpeed * (estaCorrendo ? runMultiplier : 1f) * velocidadeModificador; Vector2 velocidadeDesejada = inputMovimento * velocidadeAlvo; float suavizar = inputMovimento.magnitude > 0.01f ? acceleration : deceleration; velocidadeAtual = Vector2.Lerp(velocidadeAtual, velocidadeDesejada, suavizar * Time.deltaTime); }
    private void MoverPlayer() { rb.MovePosition(rb.position + velocidadeAtual * Time.fixedDeltaTime); }
    private void AtualizarAnimacoes() { if (!anim) return; anim.SetFloat("Horizontal", inputMovimento.x); anim.SetFloat("Vertical", inputMovimento.y); anim.SetFloat("Speed", velocidadeAtual.magnitude); anim.SetBool("CarregandoItem", estaCarregandoItem); anim.SetBool("EstaCorrendo", estaCorrendo); }
    #endregion

    #region Sistema de Itens e Ovos
    private void ProcessarInputItem() { if (Input.GetKeyDown(teclaPegarSoltar)) { if (estaCarregandoItem) SoltarItem(); else TentarPegarItem(); } }
    private void TentarPegarItem() { Collider2D[] colliders = Physics2D.OverlapCircleAll(transform.position, distanciaMaximaPegar, layerItens); float menorDistancia = float.MaxValue; ItemPickup itemMaisProximo = null; foreach (var col in colliders) { if (col.CompareTag(tagDosItens)) { float dist = Vector2.Distance(transform.position, col.transform.position); if (dist < menorDistancia) { menorDistancia = dist; itemMaisProximo = col.GetComponent<ItemPickup>(); } } } if (itemMaisProximo != null) PegarItem(itemMaisProximo); }
    private void PegarItem(ItemPickup item) { if (item == null) return; itemAtual = item; estaCarregandoItem = true; velocidadeModificador = item.GetModificadorVelocidade(); item.SerPego(pontoPegada); }
    private void SoltarItem() { if (itemAtual == null) return; itemAtual.Soltar(); Vector2 direcao = (inputMovimento.magnitude > 0.01f ? inputMovimento : Vector2.right).normalized; Rigidbody2D rbItem = itemAtual.GetComponent<Rigidbody2D>(); if (rbItem != null) { rbItem.AddForce(direcao * forcaSoltar, ForceMode2D.Impulse); } itemAtual = null; estaCarregandoItem = false; velocidadeModificador = 1f; }
    // A função IsCarryingItem() foi removida e substituída pela propriedade pública acima
    #endregion

    #region Vida e Renascimento
    public void ReceberDano(int dano)
    {
        if (!EstaVivo || invulneravel) return;
        vidaAtual = Mathf.Max(0, vidaAtual - dano);
        AtualizarUIVida();
        OnVidaMudou?.Invoke((float)vidaAtual / vidaMaxima);
        if (vidaAtual <= 0) Morrer();
        else StartCoroutine(PeriodoInvulneravel());
    }

    private IEnumerator PeriodoInvulneravel() { invulneravel = true; yield return new WaitForSeconds(tempoInvulneravel); invulneravel = false; }

    private void Morrer()
    {
        if (!EstaVivo) return;
        EstaVivo = false;
        velocidadeAtual = Vector2.zero;
        rb.velocity = Vector2.zero;
        if (anim != null) anim.SetTrigger("Morrer");
        OnPlayerMorreu?.Invoke();
        StartCoroutine(ProcessoDeRenascimento());
    }

    private IEnumerator ProcessoDeRenascimento()
    {
        yield return new WaitForSeconds(tempoParaRenascer);
        if (pontoDeRespawn != null) { transform.position = pontoDeRespawn.position; }
        else { }
        Reviver();
    }

    public void Reviver()
    {
        EstaVivo = true;
        vidaAtual = vidaMaxima;
        if (anim != null) anim.SetTrigger("Reviver");
        OnPlayerReviveu?.Invoke();
        AtualizarUIVida();
    }

    private void AtualizarUIVida()
    {
        if (heartImages == null || heartImages.Count == 0) return;
        for (int i = 0; i < heartImages.Count; i++)
        {
            int heartValue = (i + 1) * 2;
            if (vidaAtual >= heartValue) { heartImages[i].sprite = fullHeartSprite; }
            else if (vidaAtual == heartValue - 1) { heartImages[i].sprite = halfHeartSprite; }
            else { heartImages[i].sprite = emptyHeartSprite; }
        }
    }

    private void ShowDamageText(int damage)
    {
        if (damageTextPrefab != null && damageTextSpawnPoint != null)
        {
            GameObject damageTextInstance = Instantiate(damageTextPrefab, damageTextSpawnPoint.position, Quaternion.identity, damageTextSpawnPoint);
            var textComponent = damageTextInstance.GetComponentInChildren<TMPro.TextMeshProUGUI>();
            if (textComponent != null) { textComponent.text = damage.ToString(); }
            Destroy(damageTextInstance, 1f);
        }
    }
    #endregion

    #region Gizmos
    private void OnDrawGizmosSelected()
    {
        if (mostrarRaioAlcance) { Gizmos.color = corRaioAlcance; Gizmos.DrawWireSphere(transform.position, distanciaMaximaPegar); }
        if (pontoPegada != null) { Gizmos.color = Color.yellow; Gizmos.DrawWireSphere(pontoPegada.position, 0.2f); }
    }
    #endregion
}