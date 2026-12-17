using System;
using UnityEngine;

public static class MemoryVNDialogueData
{
    
public static MemoryVNLine[] GetLines(int memoryIndex)
    {
        switch (memoryIndex)
        {
            case 0:
                return CreateMemory1();

            case 1:
                return CreateMemory2();

            case 2:
                return CreateMemory3();

            case 3:
                return CreateMemory4();

            case 4:
                return CreateMemory5();

            default:
                return null;
        }
    }


    private static MemoryVNLine[] CreateMemory1()
    {
        return new MemoryVNLine[]
        {
            Line(MemorySpeaker.Narration,
                "Oh... I remember this day."),

            Line(MemorySpeaker.Narration,
                "It was just another ordinary morning."),

            Line(MemorySpeaker.Ivy,
                "Phoebe! Are you done reading that letter yet?",
                "Happy"),

            Line(MemorySpeaker.Phoebe,
                "Almost. It's another request for potion ingredients.",
                "Neutral"),

            Line(MemorySpeaker.Ivy,
                "Really? Does that mean we're going to the forest?",
                "Happy"),

            Line(MemorySpeaker.Phoebe,
                "I was planning to go alone.",
                "Neutral"),

            Line(MemorySpeaker.Ivy,
                "Whaaaaaat? Without me?!",
                "Hurt", MemoryChibiAction.IvyJump),

            Line(MemorySpeaker.Phoebe,
                "I was joking, Ivy.",
                "Happy"),

            Line(MemorySpeaker.Ivy,
                "Good thing you're a potion-maker and not a comedian.",
                "Happy"),

            Line(MemorySpeaker.Phoebe,
                "...", "Angry"),

            Line(MemorySpeaker.Ivy,
                "Pfft, now I'm joking! Well, come on! Let's go!",
                "Happy"),

            Line(MemorySpeaker.Phoebe,
                "Wait, I haven't even packed my things!",
                "Serious"),

            Line(MemorySpeaker.Ivy,
                "I'll wait for you at the path!",
                "Happy", MemoryChibiAction.IvyWalkDown),

            Line(MemorySpeaker.Phoebe,
                "Well... Of course you will.",
                "Happy", MemoryChibiAction.PhoebeFaceDown, true)
        };
    }

    private static MemoryVNLine[] CreateMemory2()
    {
        return new MemoryVNLine[]
        {
            Line(MemorySpeaker.Narration,
                "We used to walk through this forest all the time..."),

            Line(MemorySpeaker.Narration,
                "Ivy always wanted to explore every little path."),

            Line(MemorySpeaker.Ivy,
                "It's so nice out here today!",
                "Happy", MemoryChibiAction.BothStartWalking, true),

            Line(MemorySpeaker.Phoebe,
                "You say that every time.", "Happy"),

            Line(MemorySpeaker.Ivy,
                "Well, because it's true every time!", "Happy"),

            Line(MemorySpeaker.Phoebe,
                "We still have lots of ingredients to collect.",
                "Neutral"),

            Line(MemorySpeaker.Ivy,
                "Meeh. You're always thinking about work.",
                "Serious"),

            Line(MemorySpeaker.Phoebe,
                "Someone has to.", "Happy"),

            Line(MemorySpeaker.Ivy,
                "Hey, Phoebe... What's that over there?",
                "Neutral", MemoryChibiAction.BothStopWalking, true),

            Line(MemorySpeaker.Phoebe,
                "What?", "Neutral"),

            Line(MemorySpeaker.Ivy,
                "That little path! I've never seen it before.",
                "Happy"),

            Line(MemorySpeaker.Phoebe,
                "Ivy, we're not going that way.", "Worried"),

            Line(MemorySpeaker.Ivy,
                "Just a quick look! I promise!", "Happy"),

            Line(MemorySpeaker.Phoebe,
                "Wait, Ivy—", "Worried"),

            Line(MemorySpeaker.Ivy,
                "Come on! I'm curious! Don't be such a spoilsport!",
                "Happy", MemoryChibiAction.IvyRunToSign),

            Line(MemorySpeaker.Phoebe,
                "Ivy!", "Angry",
                MemoryChibiAction.PhoebeRunAfterIvy)
        };
    }


    private static MemoryVNLine[] CreateMemory3()
    {
        return new MemoryVNLine[]
        {
            Line(MemorySpeaker.Narration,
                "I followed her down that strange path..."),

            Line(MemorySpeaker.Narration,
                "By the time we noticed, the sun was already setting."),

            Line(MemorySpeaker.Phoebe,
                "Ivy... Do you recognize this place?", "Worried"),

            Line(MemorySpeaker.Ivy,
                "Ummm... Not exactly.", "Neutral"),

            Line(MemorySpeaker.Phoebe,
                "What do you mean, not exactly?", "Angry"),

            Line(MemorySpeaker.Ivy,
                "Hey, don't look at me like that! We'll find our way back.",
                "Serious"),

            Line(MemorySpeaker.Phoebe,
                "We've been walking for hours.", "Angry"),

            Line(MemorySpeaker.Ivy,
                "Has it really been that long?", "Serious"),

            Line(MemorySpeaker.Phoebe,
                "Yes! I told you we shouldn't have come this way!",
                "Angry"),

            Line(MemorySpeaker.Ivy,
                "Stop yelling at me!", "Hurt"),

            Line(MemorySpeaker.Phoebe,
                "I'm sorry. I'm just... worried.", "Worried"),

            Line(MemorySpeaker.Ivy,
                "It's okay. Look, we can follow the path back, okay?",
                "Neutral"),

            Line(MemorySpeaker.Phoebe,
                "I don't even know which path we came from...",
                "Neutral"),

            Line(MemorySpeaker.Ivy,
                "Then we'll figure it out together.", "Happy"),

            Line(MemorySpeaker.Phoebe,
                "It's getting too dark. I can barely see anything.",
                "Worried"),

            Line(MemorySpeaker.Ivy,
                "Don't you have your lantern?", "Neutral"),

            Line(MemorySpeaker.Phoebe,
                "Oh... Right.", "Neutral"),

            Line(MemorySpeaker.Phoebe,
                "There. That's better.", "Happy"),

            Line(MemorySpeaker.Ivy,
                "See? One problem solved!", "Happy"),

            Line(MemorySpeaker.Phoebe,
                "Yeah... but...", "Neutral"),

            Line(MemorySpeaker.Phoebe,
                "Let's just go home, Ivy.", "Worried"),

            Line(MemorySpeaker.Ivy,
                "Okay. No more exploring. I promise.", "Neutral")
        };
    }


    private static MemoryVNLine[] CreateMemory4()
    {
        return new MemoryVNLine[]
        {
            Line(MemorySpeaker.Phoebe,
                "That's the same tree. We've already passed it twice!",
                "Angry"),

            Line(MemorySpeaker.Ivy,
                "I'm trying to find the way, Phoebe!", "Serious"),

            Line(MemorySpeaker.Phoebe,
                "Well, it's not working!", "Angry"),

            Line(MemorySpeaker.Ivy,
                "I know! You don't have to keep reminding me!", "Hurt"),

            Line(MemorySpeaker.Phoebe,
                "We wouldn't even be here if you had listened to me!",
                "Angry"),

            Line(MemorySpeaker.Ivy,
                "There it is again.", "Angry"),

            Line(MemorySpeaker.Phoebe,
                "...What?", "Neutral"),

            Line(MemorySpeaker.Ivy,
                "It's always my fault, isn't it?", "Angry"),

            Line(MemorySpeaker.Phoebe,
                "Ivy, this isn't the time—", "Angry"),

            Line(MemorySpeaker.Ivy,
                "No! Let me finish for once!", "Angry"),

            Line(MemorySpeaker.Ivy,
                "You never take me seriously.", "Hurt"),

            Line(MemorySpeaker.Ivy,
                "Whenever I make one little mistake, you act like I've ruined everything!",
                "Hurt"),

            Line(MemorySpeaker.Phoebe,
                "That's not fair. I worry about you!", "Worried"),

            Line(MemorySpeaker.Ivy,
                "Then why does it always feel like you're angry at me?",
                "Angry"),

            Line(MemorySpeaker.Phoebe,
                "Because you never think before you act!", "Angry"),

            Line(MemorySpeaker.Ivy,
                "I'm tired of this. I'm tired of being treated like a child!",
                "Angry"),

            Line(MemorySpeaker.Phoebe,
                "And I'm tired of having to fix every mess you make!",
                "Angry"),

            Line(MemorySpeaker.Ivy,
                "...", "Serious"),

            Line(MemorySpeaker.Ivy,
                "...", "Sad"),

            ClosedIvyLine("Fine."),

            Line(MemorySpeaker.Ivy,
                "Then you won't have to worry about me anymore!",
                "Angry"),

            Line(MemorySpeaker.Phoebe,
                "Wait. Where are you going?", "Worried",
                MemoryChibiAction.IvyWalkDown),

            Line(MemorySpeaker.Phoebe,
                "Fine! Then go!", "Angry"),

            Line(MemorySpeaker.Phoebe,
                "See if I care!", "Angry"),

            Line(MemorySpeaker.Narration,
                "I remember what happened after that..."),

            Line(MemorySpeaker.Narration,
                "I waited for her to come back."),

            Line(MemorySpeaker.Narration,
                "I was too stubborn to follow her right away."),

            Line(MemorySpeaker.Narration,
                "When I finally went looking for her, she was already gone."),

            Line(MemorySpeaker.Narration,
                "I shouldn't have said those things."),

            Line(MemorySpeaker.Narration,
                "If only I had gone after her sooner...")
        };
    }


    private static MemoryVNLine ClosedIvyLine(string text)
    {
        return new MemoryVNLine
        {
            Speaker = MemorySpeaker.Ivy,
            Text = text,
            IvyExpression = IvyExpression.Sad,
            IvyEyesClosed = true,
            ChibiAction = MemoryChibiAction.None
        };
    }


    private static MemoryVNLine[] CreateMemory5()
    {
        return new MemoryVNLine[]
        {
            Line(MemorySpeaker.Narration,
                "One last piece..."),

            Line(MemorySpeaker.Narration,
                "But... this one feels so strange."),

            Line(MemorySpeaker.Narration,
                "..."),

            Line(MemorySpeaker.Narration,
                "Wait."),

            Line(MemorySpeaker.Narration,
                "This is the forest I'm standing in right now."),

            Line(MemorySpeaker.Phoebe,
                "You again?! Haven't you done enough?!", "Angry"),

            Line(MemorySpeaker.Unknown,
                "You finally remembered."),

            Line(MemorySpeaker.Phoebe,
                "What...?", "Shocked"),

            Line(MemorySpeaker.Unknown,
                "The forest. The argument. The things you said."),

            Line(MemorySpeaker.Phoebe,
                "How do you know about that?", "Worried"),

            Line(MemorySpeaker.Unknown,
                "You told her to leave. Remember?"),

            Line(MemorySpeaker.Phoebe,
                "I... I was angry.", "Worried"),

            Line(MemorySpeaker.Unknown,
                "And when she didn't come back, you waited."),

            Line(MemorySpeaker.Phoebe,
                "Stop...", "Worried"),

            Line(MemorySpeaker.Unknown,
                "You did nothing."),

            Line(MemorySpeaker.Phoebe,
                "That's not true! I went looking for her!", "Angry"),

            Line(MemorySpeaker.Unknown,
                "But it was too late."),

            Line(MemorySpeaker.Phoebe,
                "Who are you...?", "Worried"),

            Line(MemorySpeaker.Unknown,
                "You know who I am."),

            Line(MemorySpeaker.Phoebe,
                "Then show yourself!", "Angry"),

            Line(MemorySpeaker.Phoebe,
                "...Ivy? Is it really you?", "Shocked"),

            Line(MemorySpeaker.Phoebe,
                "Wait... You're the ghost who broke my lantern?!", "Shocked"),

            Line(MemorySpeaker.Ivy,
                "So... you finally remember what happened that night?", "Sad"),

            Line(MemorySpeaker.Phoebe,
                "Of course I remember you! I looked everywhere for you...", "Shocked"),

            Line(MemorySpeaker.Ivy,
                "And yet you never found me.", "Sad"),

            Line(MemorySpeaker.Phoebe,
                "I tried! I swear I tried!", "Worried"),

            Line(MemorySpeaker.Ivy,
                "I was alone, Phoebe. I was scared.", "Sad"),

            Line(MemorySpeaker.Phoebe,
                "I know... I'm so sorry.", "Shocked"),

            Line(MemorySpeaker.Ivy,
                "Sorry? Do you think that changes anything?", "Angry"),

            Line(MemorySpeaker.Phoebe,
                "Ivy, please...", "Shocked"),

            Line(MemorySpeaker.Ivy,
                "You told me to go away!", "Angry"),

            Line(MemorySpeaker.Phoebe,
                "I didn't mean it!", "Shocked"),

            Line(MemorySpeaker.Ivy,
                "BUT YOU SAID IT!", "Angry"),

            Line(MemorySpeaker.Ivy,
                "You left me to disappear.", "Angry"),

            Line(MemorySpeaker.Phoebe,
                "No... Please, Ivy...", "Shocked"),

            Line(MemorySpeaker.Ivy,
                "LOOK AT ME NOW, PHOEBE!", "Angry"),

            Line(MemorySpeaker.Unknown,
                "IT IS ALL YOUR FAULT!")
        };
    }


    private static MemoryVNLine Line(
        MemorySpeaker speaker,
        string text,
        string expression = "",
        MemoryChibiAction action = MemoryChibiAction.None,
        bool beforeLine = false)
    {
        MemoryVNLine line = new MemoryVNLine
        {
            Speaker = speaker,
            Text = text,
            ChibiAction = action,
            ActionBeforeLine = beforeLine
        };

        if (speaker == MemorySpeaker.Phoebe)
        {
            if (Enum.TryParse(expression, true,
                out PhoebeExpression phoebeExpression))
            {
                line.PhoebeExpression = phoebeExpression;
            }
            else if (!string.IsNullOrEmpty(expression))
            {
                Debug.LogWarning(
                    "Unknown Phoebe expression: " + expression);
            }
        }

        if (speaker == MemorySpeaker.Ivy)
        {
            if (Enum.TryParse(expression, true,
                out IvyExpression ivyExpression))
            {
                line.IvyExpression = ivyExpression;
            }
            else if (!string.IsNullOrEmpty(expression))
            {
                Debug.LogWarning(
                    "Unknown Ivy expression: " + expression);
            }
        }

        return line;
    }
}
