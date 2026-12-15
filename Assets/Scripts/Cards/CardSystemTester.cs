// Dosya: Assets/Scripts/Cards/CardSystemTester.cs
// SADECE TEST İÇİN. Kart sistemini Play modunda, Core'u beklemeden denemeye yarar.
// Kurulum: CardSystem bileşeninin olduğu GameObject'e bu script'i de ekleyin. Play'e basın.
// Ekranın sol üstünde butonlar çıkar; sonuçlar hem ekranda hem Console'da görünür.
// Gerçek oyun sahnesine (Game.unity) EKLEMEYİN.

using System.Collections.Generic;
using System.Text;
using Core;
using UnityEngine;

namespace StrategicCardGame.Cards
{
    [RequireComponent(typeof(CardSystem))]
    public class CardSystemTester : MonoBehaviour
    {
        private CardSystem _cards;
        private readonly List<CardInstance>[] _boards = { new List<CardInstance>(), new List<CardInstance>() };
        private string _lastMessage = "Önce 'Maçı kur' butonuna basın.";
        private Vector2 _scroll;

        private void Awake()
        {
            _cards = GetComponent<CardSystem>();
        }

        private void OnGUI()
        {
            GUILayout.BeginArea(new Rect(10, 10, 560, Screen.height - 20), GUI.skin.box);
            _scroll = GUILayout.BeginScrollView(_scroll);

            GUILayout.Label("<b>KART SİSTEMİ TESTİ</b>", RichLabel());

            if (GUILayout.Button("Maçı kur (iki deste + 10'ar kart)", GUILayout.Height(30)))
            {
                _boards[0].Clear();
                _boards[1].Clear();
                _cards.SetupMatch();
                Say("Maç kuruldu.");
            }

            for (int p = 0; p < 2; p++)
            {
                GUILayout.Space(6);
                GUILayout.Label($"<b>Oyuncu {p + 1}</b>", RichLabel());
                GUILayout.BeginHorizontal();

                if (GUILayout.Button("İlk kartı değiştir"))
                {
                    var hand = _cards.GetHand(p);
                    if (hand.Count == 0) Say($"Oyuncu {p + 1}: el boş.");
                    else
                    {
                        string name = NameOf(hand[0]);
                        bool ok = _cards.Mulligan(p, hand[0].instanceId);
                        Say(ok ? $"Oyuncu {p + 1}: {name} değiştirildi. Kalan hak: {_cards.GetMulligansRemaining(p)}"
                               : $"Oyuncu {p + 1}: değiştirme reddedildi (hak bitti ya da mulligan tamam).");
                    }
                }

                if (GUILayout.Button("Hazırım"))
                {
                    _cards.FinishMulligan(p);
                    Say($"Oyuncu {p + 1}: mulligan bitti. Deste: {_cards.GetDeckCount(p)}");
                }

                if (GUILayout.Button("1 kart çek"))
                {
                    int n = _cards.Draw(p, 1);
                    Say(n == 1 ? $"Oyuncu {p + 1}: kart çekti." : $"Oyuncu {p + 1}: deste boş, çekilemedi.");
                }

                if (GUILayout.Button("İlk kartı oyna"))
                    PlayFirstCard(p);

                GUILayout.EndHorizontal();
                GUILayout.Label(Describe(p), RichLabel());
            }

            GUILayout.Space(6);
            GUILayout.Label($"<b>Son işlem:</b> {_lastMessage}", RichLabel());

            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }

        /// <summary>
        /// Core'daki BoardManager'ın yaptığını taklit eder: kartı sahaya koyar, OnCardPlayedToBoard'u tetikler,
        /// sonra kartın yeteneğini AbilityResolver ile uygular (hedefli yeteneklerde ilk geçerli hedef seçilir).
        /// </summary>
        private void PlayFirstCard(int p)
        {
            var hand = _cards.GetHand(p);
            if (hand.Count == 0) { Say($"Oyuncu {p + 1}: el boş."); return; }

            var card = hand[0];
            var data = _cards.GetCardData(card.cardId);
            int enemy = 1 - p;

            card.ChangeZone(CardZone.Board);
            _boards[p].Add(card);
            GameEvents.OnCardPlayedToBoard?.Invoke(card, p);   // CardSystem kartı elden çıkarır

            string target = null;
            if (AbilityResolver.RequiresTarget(data))
            {
                var targets = AbilityResolver.GetValidTargets(data, card, _boards[p], _boards[enemy]);
                if (targets.Count > 0) target = targets[0].instanceId;
            }

            AbilityResolver.Resolve(data, card, target, _boards[p], _boards[enemy], _cards.GetPlayer(p));
            Say($"Oyuncu {p + 1}: {NameOf(card)} oynandı ({data.abilityType} {data.abilityValue}). " +
                $"Puan: {Score(0)} - {Score(1)}");
        }

        private string Describe(int p)
        {
            var sb = new StringBuilder();
            var hand = _cards.GetHand(p);
            sb.Append($"El ({hand.Count}): ");
            for (int i = 0; i < hand.Count; i++)
                sb.Append(i == 0 ? "" : ", ").Append($"{NameOf(hand[i])} [{hand[i].currentPower}]");
            sb.Append($"\nDeste: {_cards.GetDeckCount(p)}   Mulligan hakkı: {_cards.GetMulligansRemaining(p)}");
            sb.Append($"\nSaha ({_boards[p].Count}, puan {Score(p)}): ");
            for (int i = 0; i < _boards[p].Count; i++)
                sb.Append(i == 0 ? "" : ", ").Append($"{NameOf(_boards[p][i])} [{_boards[p][i].currentPower}]");
            return sb.ToString();
        }

        private int Score(int p)
        {
            int total = 0;
            foreach (var c in _boards[p]) total += c.currentPower;
            return total;
        }

        private string NameOf(CardInstance card)
        {
            var data = _cards.GetCardData(card.cardId);
            return data != null ? data.cardName : card.cardId;
        }

        private void Say(string message)
        {
            _lastMessage = message;
            Debug.Log("[Card System Tester] " + message);
        }

        private static GUIStyle RichLabel()
        {
            var style = new GUIStyle(GUI.skin.label) { richText = true, wordWrap = true };
            return style;
        }
    }
}
