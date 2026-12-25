using Script.Enemy;
using Script.ManagerGame;
using Script.Player;
using UnityEngine;

namespace Script.World
{
    // The coins lost on death (LostCoins): a dark, turning gem with sparks rising from it.
    public class CoinPile : MonoBehaviour
    {
        private static readonly Color Tint = new Color(0.65f, 0.45f, 0.9f, 0.9f);

        private Vector3 rest;
        private SpriteRenderer look;
        private float nextSpark;
        private int amount;

        public static void Place(Vector2 at, int coins)
        {
            GameObject pile = new GameObject("Lost Coins");
            pile.transform.position = at + Vector2.up * 0.6f;
            SpriteRenderer look = pile.AddComponent<SpriteRenderer>();
            look.sprite = RuntimeUI.CoinIcon;
            look.color = Tint;
            look.sortingLayerName = "Item";
            if (look.sprite != null) pile.transform.localScale = Vector3.one * (1.2f / look.sprite.bounds.size.x);
            SpriteFx.Loop(look, "Purple");
            CircleCollider2D reach = pile.AddComponent<CircleCollider2D>();
            reach.isTrigger = true;
            reach.radius = 1.2f / pile.transform.localScale.x; // in the sprite's own units
            CoinPile coinPile = pile.AddComponent<CoinPile>();
            coinPile.amount = coins;
            coinPile.look = look;
            coinPile.rest = pile.transform.position;
        }

        private void Update()
        {
            transform.position = rest + Vector3.up * (Mathf.Sin(Time.time * 2f) * 0.15f);
            if (Time.time < nextSpark) return;
            nextSpark = Time.time + 0.5f;
            EnemyFx.Burst(look, transform.position, Tint, 4, 1.2f, 0.8f, -0.3f);
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (!other.CompareTag("Player") || amount <= 0) return;
            LostCoins.Recover();
            EnemyFx.Burst(look, transform.position, new Color(1f, 0.85f, 0.3f), 30, 6f, 0.6f);
            SpriteFx.Play(SpriteFx.Kind.Spark, transform.position, 3f, look);
            if (other.TryGetComponent(out PlayerHUD hud)) hud.ShowMessage("<size=60%>Recovered " + amount + " coins</size>", 2.5f);
            amount = 0;
            Destroy(gameObject);
        }
    }
}
