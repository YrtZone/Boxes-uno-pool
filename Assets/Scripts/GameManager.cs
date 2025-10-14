using UnityEngine;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    [Header("Telas de UI")]
    [Tooltip("Arraste o painel/tela de vitória aqui")]
    [SerializeField] private GameObject painelDeVitoria;

    // =====> NOVAS VARIÁVEIS <=====
    [Header("Condição de Vitória")]
    [Tooltip("Quantos locais o jogador precisa visitar para vencer.")]
    [SerializeField] private int locaisParaVencer = 5;

    private int locaisVisitados = 0;
    // =============================

    private void Awake()
    {
        if (Instance == null) { Instance = this; }
        else { Destroy(gameObject); }
    }

    private void Start()
    {
        if (painelDeVitoria != null)
        {
            painelDeVitoria.SetActive(false);
        }
    }

    // =====> NOVO MÉTODO <=====
    // Este método será chamado por cada 'LocalDeVitoria'
    public void RegistrarLocalVisitado()
    {
        locaisVisitados++;
        Debug.Log($"Local visitado! Progresso: {locaisVisitados} / {locaisParaVencer}");

        // Verifica se o jogador já visitou todos os locais
        if (locaisVisitados >= locaisParaVencer)
        {
            VencerJogo();
        }
    }
    // ========================

    public void VencerJogo()
    {
        Debug.Log("GameManager foi notificado da vitória!");

        if (painelDeVitoria != null)
        {
            painelDeVitoria.SetActive(true);
        }

        Time.timeScale = 0f;
    }
}