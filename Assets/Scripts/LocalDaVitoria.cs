using UnityEngine;

public class LocalDaVitoria : MonoBehaviour 
{
    private bool jaFoiAtivado = false;

    [SerializeField] private Sprite spriteAtivado;
    private SpriteRenderer spriteRenderer;

    private void Start()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!jaFoiAtivado && other.CompareTag("Player"))
        {
            jaFoiAtivado = true;

            Debug.Log($"Local '{gameObject.name}' foi ativado!");

            if (GameManager.Instance != null)
            {
                GameManager.Instance.RegistrarLocalVisitado();
            }

            if (spriteRenderer != null && spriteAtivado != null)
            {
                spriteRenderer.sprite = spriteAtivado;
            }
        }
    }
}