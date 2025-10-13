using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(Collider2D))]
public class ItemPickup : MonoBehaviour
{
    [Header("Efeitos no Jogador")]
    [Tooltip("O quanto a velocidade do jogador é reduzida enquanto carrega este item (1.0 = sem redução, 0.5 = 50% mais lento).")]
    [SerializeField] private float modificadorVelocidade = 0.7f; 

    private Rigidbody2D rb;
    private Collider2D col;
    private bool estaSendoCarregado = false;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        col = GetComponent<Collider2D>();
    }

    public float GetModificadorVelocidade()
    {
        return modificadorVelocidade;
    }

    public void SerPego(Transform pontoPegada)
    {
        estaSendoCarregado = true;
        rb.isKinematic = true;
        rb.velocity = Vector2.zero;
        col.enabled = false;
        transform.SetParent(pontoPegada);
        transform.localPosition = Vector3.zero;
    }

    public void Soltar()
    {
        if (!estaSendoCarregado) return;
        estaSendoCarregado = false;
        transform.SetParent(null);
        rb.isKinematic = false;
        col.enabled = true;
    }
}