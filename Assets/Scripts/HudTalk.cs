using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Qarya
{
    /// <summary>People talking at the bottom of the screen, and the bars and title of special views.</summary>
    public partial class Hud
    {
        public event Action LineShown;
        /// <summary>What is being said.</summary>
        public LineDef Line { get; private set; }

        VisualElement talk, talkFace, talkPhoto;
        Label talkName, talkText, talkSkip, momentTitle;
        readonly Queue<LineDef> talkLines = new Queue<LineDef>();
        Action talkDone;
        int talkFrame;
        bool talkPressed;

        public bool Talking => talk.style.display == DisplayStyle.Flex;

        void BuildTalk()
        {
            momentTitle = Text(root, "", "moment-title");
            talk = new VisualElement { name = "talk" };
            talk.AddToClassList("talk-area");
            // The touch that opened it must not also turn the page.
            talk.RegisterCallback<PointerDownEvent>(_ => talkPressed = Time.frameCount > talkFrame + 1);
            talk.RegisterCallback<ClickEvent>(_ => { if (talkPressed) NextLine(); talkPressed = false; });
            talkPhoto = Box(talk, "talk-photo");
            var box = Box(talk, "talk-box");
            box.style.backgroundImage = paperPanel;
            talkFace = Box(box, "talk-portrait");
            var side = Box(box, "talk-side");
            talkName = Text(side, "", "talk-name");
            talkText = Text(side, "", "talk-line");
            Text(box, "اكبس للمتابعة", "talk-more");
            var skip = new Button(() => { talkLines.Clear(); NextLine(); }) { name = "talk-skip", text = "تخطّي" };
            skip.AddToClassList("talk-skip");
            box.Add(skip);
            root.Add(talk);
            talk.style.display = DisplayStyle.None;
        }

        public void Talk(IEnumerable<LineDef> lines, Action done = null, PhotoDef photo = null)
        {
            talkLines.Clear();
            foreach (var l in lines) talkLines.Enqueue(l);
            talkDone = done;
            talkFrame = Time.frameCount;
            talkPressed = false;
            talkPhoto.style.display = photo == null ? DisplayStyle.None : DisplayStyle.Flex;
            if (photo != null) talkPhoto.style.backgroundImage = photo.picture;
            talk.Q("talk-skip").style.display = talkLines.Count > 1 ? DisplayStyle.Flex : DisplayStyle.None;
            talk.style.display = DisplayStyle.Flex;
            talk.BringToFront();
            NextLine();
        }

        void NextLine()
        {
            if (talkLines.Count == 0)
            {
                talk.style.display = DisplayStyle.None;
                var done = talkDone;
                talkDone = null;
                done?.Invoke();
                return;
            }
            var line = Line = talkLines.Dequeue();
            talkFace.style.backgroundImage = Face(line.who);
            talkFace.style.display = Face(line.who) ? DisplayStyle.Flex : DisplayStyle.None;
            talkName.text = line.who == "donkey" ? farm.DonkeyName : FarmStory.NameOf(config, line.who);
            talkText.text = line.text;
            LineShown?.Invoke();
            if (Options.Calm) return;
            talkFace.AddToClassList("talk-pop");
            talkFace.schedule.Execute(() => talkFace.RemoveFromClassList("talk-pop")).StartingIn(20);
        }

        /// <summary>1 hides the picture, like an eye that closes.</summary>
        [NonSerialized] public float curtain;

        /// <summary>Bars and title of a special view. share is 0 in the normal view.</summary>
        public void ShowMoment(float share, string title)
        {
            if (share <= 0 && curtain <= 0 && momentTitle.style.opacity == 0 && !root.ClassListContains("moment")) return;
            barTop.style.height = barBottom.style.height = Length.Percent(Mathf.Lerp(9 * share, 51, curtain));
            root.EnableInClassList("moment", share > 0.15f || curtain > 0.1f);
            if (title != null) momentTitle.text = title;
            momentTitle.style.opacity = title == null ? Mathf.Min(share, momentTitle.style.opacity.value) : Mathf.InverseLerp(0.5f, 1, share);
        }
    }
}
