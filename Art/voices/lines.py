"""Who speaks, how, and what. Marks over the letters are there only where the voice needs them."""
CAST = {
    # pitch: middle of the voice in Hz, throat: longer (<1) or shorter (>1) than the base voice, lively: how far the pitch swings,
    # feel / hold: how strongly it acts and how strictly it keeps to the text, slow: pace of the finished line.
    "jiddo":  dict(pitch=100, throat=.93, lively=.95, feel=.50, hold=.35, slow=1.06),
    "teta":   dict(pitch=188, throat=1.15, lively=1.05, feel=.55, hold=.35, slow=1.05),
    "donkey": dict(pitch=138, throat=.84, lively=1.55, feel=.85, hold=.30, slow=1.0),
}
BASE = "أهلا وسهلا فيكم يا جماعة، كيف حالكم اليوم؟ إن شاء الله كلكم بخير. الجو حلو كثير، والأرض خضرا، والشاي جاهز."
LINES = {
    "jiddo": ["أهلا وسهلا يا ابني، نوّرت المزرعة.", "الزيتونة ما بتِسْتَعجِل، ولا إنتَ لازِم تِسْتَعجِل.", "شايف هالأرض؟ كل حجر فيها بيعرفني."],
    "teta": ["أكَلْت إشِي يا حبيبي؟ وِجْهَك أصفَر، تَعال كُول!", "صباح الخير والورد! الشاي عالنار.", "جدّك بيعمل حاله ما بيتعب، راقبه وهو بيقعد!"],
    "donkey": ["يا صاحبي! أنا مش حمار، أنا تكسي القرية!", "جِدَّك أخَفّ مِن حَجَر المَعْصَرة، بَسّ لا تِحْكيلُه.", "المطر للزرع حلو، وللحمير نص نص!"],
}
