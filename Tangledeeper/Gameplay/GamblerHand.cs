using System.Collections.Generic;
using Tangledeeper.Focus;
using Tangledeeper.Speech;

namespace Tangledeeper.Gameplay {
    /// <summary>
    /// The Gambler's poker hand. The game shows a drawn card only as floating battle text and the
    /// hand (its poker rank and effect) only on mouse hover, so neither reaches the combat log. This
    /// speaks each card as it is drawn and gives the status read (Y) the whole hand, all in the
    /// game's own words (<c>card_num_of_suit</c>, the hand names and effects).
    /// </summary>
    internal static class GamblerHand {
        // The cards already announced, by identity: a draw adds one; using the hand empties it.
        private static readonly List<PlayingCard> Announced = new List<PlayingCard>();
        // False until the hand has been seen once in this game, so a hand held when a save loads is
        // taken as known rather than read out as fresh draws.
        private static bool _primed;

        /// <summary>Newly drawn cards to speak this frame, or null. Call every frame in play.</summary>
        public static MessageBuilder Poll() {
            HeroPC hero = GameMasterScript.heroPCActor;
            if (hero == null || !GameMasterScript.actualGameStarted || hero.gamblerHand == null) {
                Announced.Clear();
                _primed = false;
                return null;
            }

            MessageBuilder message = null;
            if (!_primed) {
                _primed = true;
                Announced.AddRange(hero.gamblerHand);
                return null;
            }
            foreach (PlayingCard card in hero.gamblerHand) {
                if (!Announced.Contains(card)) {
                    message = message ?? new MessageBuilder();
                    message.ListItem(CardName(card));
                }
            }
            Announced.Clear();
            Announced.AddRange(hero.gamblerHand);
            return message;
        }

        /// <summary>Append the hand, if the hero holds one: each card, then its poker rank and effect.</summary>
        public static void AppendHand(MessageBuilder message, HeroPC hero) {
            if (hero.gamblerHand == null || hero.gamblerHand.Count == 0) {
                return;
            }

            foreach (PlayingCard card in hero.gamblerHand) {
                message.ListItem(CardName(card));
            }
            message.ListItem(GameLabelReader.Clean(UIManagerScript.singletonUIMS.ReturnGamblerHandText()));
        }

        // "Ace of Spades", as the game's own draw text names it.
        private static string CardName(PlayingCard card) {
            StringManager.SetTag(0, PlayingCard.faceNames[(int)card.face]);
            StringManager.SetTag(1, PlayingCard.suitNames[(int)card.suit]);
            return GameLabelReader.Clean(StringManager.GetString("card_num_of_suit"));
        }
    }
}
