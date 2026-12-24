using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Qarya
{
    /// <summary>Two small games: picking olives on the beat and rolling dough to the right size. Playing is free, a prize comes once in a while.</summary>
    public partial class Hud
    {
        /// <summary>How well one move went: 0, 1 or 2.</summary>
        public event Action<int> GamePlayed;
        /// <summary>Which game and how many stars. Returns the prize, or null.</summary>
        public Func<string, int, Stack> GameFinished;

        class Play
        {
            public string kind, said = "";
            public int round, score, stars;
            public float since, ring, goal = 1;
            public Vector2 at = new Vector2(0.5f, 0.5f);
            public bool holding, over;
            public Stack prize;
        }
        Play play;
        const int OliveRounds = 10, DoughRounds = 5;

        /// <summary>For the automated playtest: how far the ring or the dough is from the right size.</summary>
        public float GameGap => play.ring - play.goal;
        public bool GameOver => play.over;
        public int GameStars => play.stars;

        int Rounds => play.kind == "olives" ? OliveRounds : DoughRounds;

        public void OpenGame(string kind)
        {
            play = new Play { kind = kind };
            NextRound();
            Open(kind == "olives" ? "قطاف عالإيقاع" : "رقّ العجين", BuildGame);
        }

        void NextRound()
        {
            play.since = Time.time;
            play.holding = false;
            play.ring = play.kind == "olives" ? 2.6f : 0.3f;
            if (play.kind == "olives") play.at = new Vector2(UnityEngine.Random.Range(0.15f, 0.85f), UnityEngine.Random.Range(0.32f, 0.68f));
            else play.goal = UnityEngine.Random.Range(0.75f, 1.2f);
        }

        void Judge(int quality)
        {
            play.score += quality;
            play.said = quality > 1 ? "ممتاز!" : quality > 0 ? "منيح" : "راحت عليك";
            GamePlayed?.Invoke(quality);
            if (++play.round < Rounds) NextRound();
            else
            {
                float share = play.score / (Rounds * 2f);
                play.stars = share >= 0.75f ? 3 : share >= 0.45f ? 2 : share >= 0.2f ? 1 : 0;
                play.over = true;
                play.prize = GameFinished?.Invoke(play.kind, play.stars);
            }
            RebuildPanel();
        }

        void BuildGame()
        {
            if (play.over) { BuildGameEnd(); return; }
            bool olives = play.kind == "olives";
            Text(window, olives ? "اكبس لما الطوق يصير قد الزيتونة" : "اكبس وضلّك كابس، واترك لما العجين يوصل الخط", "hint");
            var stage = new VisualElement { name = "game-stage" };
            stage.AddToClassList("stage");
            window.Add(stage);
            var thing = Icon(stage, config.Item(olives ? "olive" : "bread").icon, "stage-thing");
            if (!olives) thing.style.backgroundImage = StyleKeyword.None;
            thing.EnableInClassList("dough", !olives);
            var ring = Box(stage, "stage-ring");
            ring.EnableInClassList("stage-goal", !olives);
            Text(stage, play.said, "stage-said");
            Text(window, $"{play.round + 1} من {Rounds}", "hint");

            void Size(VisualElement e, float size)
            {
                e.style.width = e.style.height = size;
                e.style.left = play.at.x * 980 - size / 2;
                e.style.top = play.at.y * 380 - size / 2;
            }
            live += () =>
            {
                float t = Time.time - play.since;
                if (olives)
                {
                    play.ring = Mathf.Lerp(2.6f, 0.45f, t / Mathf.Lerp(1.5f, 1.0f, play.round / (float)OliveRounds));
                    Size(thing, 130);
                    Size(ring, 130 * play.ring);
                    if (play.ring <= 0.5f) Judge(0);
                    return;
                }
                if (play.holding) play.ring = 0.3f + t * (0.45f + play.round * 0.09f);
                Size(thing, 250 * play.ring);
                Size(ring, 250 * play.goal);
                if (play.ring > 1.42f) Judge(0);
            };
            int opened = openedFrame;
            stage.RegisterCallback<PointerDownEvent>(_ =>
            {
                if (Time.frameCount <= opened + 1) return;
                if (olives) { float gap = Mathf.Abs(GameGap); Judge(gap < 0.18f ? 2 : gap < 0.42f ? 1 : 0); }
                else { play.holding = true; play.since = Time.time; }
            });
            void Release()
            {
                if (olives || !play.holding) return;
                float gap = Mathf.Abs(GameGap);
                Judge(gap < 0.07f ? 2 : gap < 0.16f ? 1 : 0);
            }
            stage.RegisterCallback<PointerUpEvent>(_ => Release());
            stage.RegisterCallback<PointerLeaveEvent>(_ => Release());
        }

        void BuildGameEnd()
        {
            var row = Box(window, "stars");
            row.AddToClassList("centred");
            for (int i = 0; i < 3; i++) Icon(row, starIcon, "talk-face").style.opacity = i < play.stars ? 1 : 0.2f;
            Text(window, play.stars switch { 3 => "إيدك ذهب يا جدّي!", 2 => "شغل مرتّب!", 1 => "بداية منيحة", _ => "جرّب كمان مرة" }, "window-title");
            string prize = play.prize is { count: > 0 } p ? $"جائزتك: {config.Item(p.id).displayName} ×{p.count}"
                : play.stars > 0 && farm.GameSecondsLeft(play.kind) > 0 ? $"الجائزة الجاي بعد {Lasting(farm.GameSecondsLeft(play.kind))}، والعب قد ما بدك" : "";
            Text(window, prize, "hint");
            var buttons = Box(window, "buttons");
            TextButton(buttons, "كمان مرة", "action", () => OpenGame(play.kind)).name = "game-again";
            TextButton(buttons, "خلصت", "action", ClosePanel).name = "game-done";
        }
    }
}
