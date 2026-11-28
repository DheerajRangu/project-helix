using System;
using ProjectRex;

internal static class TraversalMathRegression
{
    static void Main()
    {
        var tuning=new RexTraversalTuning();
        Close(tuning.GroundSpeed(0,false,false),0,.001f,"idle");
        Close(tuning.GroundSpeed(.48f,false,false),1.8f,.001f,"walk");
        Close(tuning.GroundSpeed(1,false,false),4.5f,.001f,"jog");
        Close(tuning.GroundSpeed(1,true,false),7,.001f,"sprint");
        Close(tuning.GroundSpeed(1,false,true),18,.001f,"super sprint");
        for (int index=1;index<=100;index++)
        {
            float lighter=(index-1)*.01f;
            float heavier=index*.01f;
            if (tuning.GroundSpeed(lighter,false,false)>=tuning.GroundSpeed(heavier,false,false) ||
                tuning.GroundSpeed(lighter,false,true)>=tuning.GroundSpeed(heavier,false,true))
                throw new InvalidOperationException("Stick speed did not increase with input.");
        }

        float tap=tuning.JumpSpeed(0);
        float mid=tuning.JumpSpeed(tuning.chargeSeconds*.5f);
        float full=tuning.JumpSpeed(tuning.chargeSeconds);
        Close(Height(tap,tuning.gravity),1.45f,.001f,"tap jump apex");
        Close(Height(full,tuning.gravity),12,.001f,"charged jump apex");
        Close(tuning.JumpSpeed(tuning.chargeSeconds*2),full,.001f,"maximum charge saturation");
        if (!(tap<mid && mid<full)) throw new InvalidOperationException("Charge progression is invalid.");
        foreach (int fps in new[] {20,30,60,120})
        {
            float dt=1f/fps;
            float remaining=tuning.dashDistance, moved=0;
            int steps=0;
            while (remaining>.001f && steps++<fps)
            {
                float step=Math.Min(remaining,tuning.dashDistance/tuning.dashSeconds*dt);
                remaining-=step;
                moved+=step;
            }
            Close(moved,12,.001f,"unobstructed dash distance at "+fps+" Hz");

            float vertical=full, y=0, apex=0;
            while (vertical>0)
            {
                vertical-=tuning.gravity*dt;
                y+=vertical*dt;
                apex=Math.Max(apex,y);
            }
            Close(apex,12,.65f,"sampled charged jump at "+fps+" Hz");
        }
        Console.WriteLine("Traversal tuning passed. Walk, jog, normal and super sprint, jump charge and 20–120 Hz open-space math.");
        Console.WriteLine("This check runs without Unity physics, animation or a rendered scene.");
    }

    static float Height(float velocity,float gravity) => velocity*velocity/(2*gravity);

    static void Close(float actual,float expected,float tolerance,string label)
    {
        if (Math.Abs(actual-expected)>tolerance)
            throw new InvalidOperationException($"{label}: expected {expected}, got {actual}.");
    }
}
