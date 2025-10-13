using UnityEngine;
using System.Collections;

public class GalinhaInimiga : MonoBehaviour
{
    // Enum com os novos estados de comportamento
    private enum EstadoIA
    {
        PatrulhandoONinho,         // Comportamento padrão: patrulha aleatória ao redor do ninho.
        RetornandoAoNinho,         // Se estiver longe do ninho (sem estar em alerta), volta para ele.
        PerseguindoOJogador,       // Viu o jogador (sem o ovo) e está o perseguindo.
        ProcurandoOJogador,        // Perdeu o jogador de vista e está procurando na última área conhecida.
        PerseguindoLadraoDoOvo     // O JOGADOR PEGOU O OVO! Perseguição implacável.
    }

    [Header("Referências")]
    [Tooltip("ARRASTE O OBJETO DO OVO AQUI! Essencial para a galinha saber o que proteger.")]
    [SerializeField] private ItemPickup ovo;
    private Transform playerTransform;
    private Animator animator;

    [Header("Configurações de IA e Visão")]
    [SerializeField] private float velocidadePerseguicao = 3.0f;
    [SerializeField] private float velocidadePatrulha = 1.5f;
    [Tooltip("Distância em que a galinha 'vê' o jogador e começa a persegui-lo.")]
    [SerializeField] private float raioDeVisao = 8f;
    [Tooltip("Distância que o jogador precisa alcançar para a galinha o 'perder de vista'. (Deve ser MAIOR que o Raio de Visão)")]
    [SerializeField] private float raioParaPerderDeVista = 12f;
    [Tooltip("Por quanto tempo (em segundos) a galinha procura o jogador antes de desistir e voltar ao ninho.")]
    [SerializeField] private float tempoDeBusca = 5f;

    [Header("Configurações do Ninho")]
    [Tooltip("Raio da área ao redor do ninho que a galinha vai patrulhar.")]
    [SerializeField] private float raioDePatrulhaDoNinho = 5f;

    [Header("Configurações de Dano e Ataque")]
    [SerializeField] private int danoCausado = 1;
    [SerializeField] private float tempoEntreAtaques = 1f;
    private bool podeAtacar = true;

    private EstadoIA estadoAtual;
    private Rigidbody2D rb;

    private Vector2 ninhoPosicao; // Posição original do ovo/ninho
    private Vector2 ultimaPosicaoVistaDoJogador;
    private float temporizadorDeBusca;

    // Variáveis para patrulha aleatória
    private Vector2 pontoAlvoPatrulha;
    private float temporizadorPontoAlvo;

    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        animator = GetComponent<Animator>();

        if (PlayerController.Instance != null)
        {
            playerTransform = PlayerController.Instance.transform;
        }
        else
        {
            Debug.LogError("PlayerController.Instance não encontrado!");
        }

        if (ovo != null)
        {
            ninhoPosicao = ovo.transform.position;
        }
        else
        {
            Debug.LogError("Ovo não foi atribuído! A galinha usará sua posição inicial como ninho.");
            ninhoPosicao = transform.position;
        }

        estadoAtual = EstadoIA.RetornandoAoNinho; // Começa querendo ir para o ninho
    }

    void Update()
    {
        if (playerTransform == null)
        {
            PararMovimento();
            return;
        }

        AtualizarEstadoDaIA();
        ExecutarLogicaDoEstado();
        AtualizarAnimacao();
    }

    private void AtualizarEstadoDaIA()
    {
        bool jogadorTemOvo = ovo != null && PlayerController.Instance.IsCarryingItem && PlayerController.Instance.CurrentItem == ovo;
        float distanciaParaJogador = Vector2.Distance(transform.position, playerTransform.position);

        // --- REGRA 1: JOGADOR PEGOU O OVO (PRIORIDADE MÁXIMA) ---
        if (jogadorTemOvo)
        {
            estadoAtual = EstadoIA.PerseguindoLadraoDoOvo;
            ultimaPosicaoVistaDoJogador = playerTransform.position;
            return;
        }
        // Se a galinha estava perseguindo o ladrão, mas ele soltou o ovo
        if (estadoAtual == EstadoIA.PerseguindoLadraoDoOvo && !jogadorTemOvo)
        {
            // Ela vai procurar na última área que viu o ladrão
            estadoAtual = EstadoIA.ProcurandoOJogador;
            temporizadorDeBusca = tempoDeBusca;
        }

        // --- DECISÕES QUANDO O OVO ESTÁ SEGURO ---
        switch (estadoAtual)
        {
            case EstadoIA.PatrulhandoONinho:
            case EstadoIA.RetornandoAoNinho:
                if (distanciaParaJogador < raioDeVisao)
                {
                    estadoAtual = EstadoIA.PerseguindoOJogador;
                }
                break;

            case EstadoIA.PerseguindoOJogador:
                if (distanciaParaJogador > raioParaPerderDeVista)
                {
                    estadoAtual = EstadoIA.ProcurandoOJogador;
                    temporizadorDeBusca = tempoDeBusca; // Inicia o timer de busca
                }
                ultimaPosicaoVistaDoJogador = playerTransform.position;
                break;

            case EstadoIA.ProcurandoOJogador:
                if (distanciaParaJogador < raioDeVisao)
                {
                    estadoAtual = EstadoIA.PerseguindoOJogador; // Reencontrou o jogador!
                }
                else
                {
                    temporizadorDeBusca -= Time.deltaTime;
                    if (temporizadorDeBusca < 0)
                    {
                        estadoAtual = EstadoIA.RetornandoAoNinho; // Desistiu de procurar
                    }
                }
                break;
        }
    }

    private void ExecutarLogicaDoEstado()
    {
        switch (estadoAtual)
        {
            case EstadoIA.RetornandoAoNinho:
                MoverEmDirecaoAoAlvo(ninhoPosicao, velocidadePatrulha);
                // Quando chegar perto o suficiente, começa a patrulhar
                if (Vector2.Distance(transform.position, ninhoPosicao) < 1f)
                {
                    estadoAtual = EstadoIA.PatrulhandoONinho;
                }
                break;

            case EstadoIA.PatrulhandoONinho:
                LogicaDePatrulha(ninhoPosicao, raioDePatrulhaDoNinho);
                break;

            case EstadoIA.PerseguindoOJogador:
            case EstadoIA.PerseguindoLadraoDoOvo:
                MoverEmDirecaoAoAlvo(playerTransform.position, velocidadePerseguicao);
                break;

            case EstadoIA.ProcurandoOJogador:
                // Patrulha ao redor da última posição onde viu o jogador
                LogicaDePatrulha(ultimaPosicaoVistaDoJogador, raioDePatrulhaDoNinho * 1.5f); // Procura numa área maior
                break;
        }
    }

    private void LogicaDePatrulha(Vector2 centro, float raio)
    {
        temporizadorPontoAlvo -= Time.deltaTime;
        if (temporizadorPontoAlvo < 0 || Vector2.Distance(transform.position, pontoAlvoPatrulha) < 0.5f)
        {
            pontoAlvoPatrulha = centro + Random.insideUnitCircle * raio;
            temporizadorPontoAlvo = Random.Range(3f, 6f);
        }
        MoverEmDirecaoAoAlvo(pontoAlvoPatrulha, velocidadePatrulha);
    }

    private void MoverEmDirecaoAoAlvo(Vector2 alvo, float velocidade)
    {
        Vector2 direcao = (alvo - (Vector2)transform.position).normalized;
        rb.velocity = direcao * velocidade;
        VirarSprite(direcao);
    }

    private void PararMovimento()
    {
        rb.velocity = Vector2.zero;
    }

    private void VirarSprite(Vector2 direcao)
    {
        if (direcao.x > 0.1f) transform.localScale = new Vector3(1, 1, 1);
        else if (direcao.x < -0.1f) transform.localScale = new Vector3(-1, 1, 1);
    }

    private void AtualizarAnimacao()
    {
        bool estaSeMovendo = rb.velocity.magnitude > 0.1f;
        animator.SetBool("EstaSeMovendo", estaSeMovendo);
    }

    // =========================================================================
    // ======> A ÚNICA MUDANÇA ESTÁ AQUI <======
    // O método OnCollisionEnter2D foi substituído pelo método OnTriggerStay2D
    // =========================================================================
    private void OnTriggerStay2D(Collider2D other)
    {
        // Verifica se o objeto que entrou na área é o "Player" e se a galinha pode atacar
        if (podeAtacar && other.gameObject.CompareTag("Player"))
        {
            // Tenta pegar o componente PlayerController para verificar se ele está vivo e para causar dano
            PlayerController player = other.gameObject.GetComponent<PlayerController>();

            // Causa dano apenas se o jogador foi encontrado e está vivo
            if (player != null && player.EstaVivo)
            {
                player.ReceberDano(danoCausado);
                // Inicia o tempo de espera para o próximo ataque.
                StartCoroutine(TempoDeEsperaAtaque());
            }
        }
    }

    private IEnumerator TempoDeEsperaAtaque()
    {
        podeAtacar = false;
        yield return new WaitForSeconds(tempoEntreAtaques);
        podeAtacar = true;
    }
}