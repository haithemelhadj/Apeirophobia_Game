using UnityEngine;
using UnityEngine.InputSystem;

namespace Apeirophobia.RollCall
{
    public sealed class ListeningWall : MonoBehaviour
    {
        public enum Beat { Dormant, Split, Carry, Distract, Listen, Reply, Open, Safe }
        public Beat Stage { get; private set; }
        public Transform[] leaves, horns, doors, windows;
        public Light[] lights;
        public Transform joint, sleeve, pointer, wheel, bird, mist, foot, head;
        public BoxCollider deck, rails, leftEnd, rightEnd, lowerRail;
        public AudioSource[] resonance;
        public AudioSource air;
        public string Prompt { get; private set; }
        public Vector3? Point { get; private set; }
        public bool Upstairs { get; private set; }
        public bool Moving => stairTime>0;
        public float Darkness => Mathf.Clamp01(1-Mathf.Abs(fade-.5f)*2);
        public int Heard { get; private set; }
        public int Target { get; private set; }
        public float Attention { get; private set; }

        PromisePassage story;
        TheoMotor motor;
        TheoContact hands;
        LanternKeeper keeper;
        Vector3 shelf, fold, start, retry;
        readonly Vector3[] sockets=new Vector3[3];
        readonly float[] swing=new float[3];
        float time, fade, alarm, stairTime, ring, answer, needle, replyTime, suspicion;
        bool outward, sent, warned, returned;
        int sounding, previous;
        float Centre => sockets[1].z+1.242f;
        float Outlet(int index) => sockets[index].z+1.242f;
        const float Interval=1.33f;

        public void Initialize(PromisePassage passage,TheoMotor controller,TheoContact contact)
        {
            story=passage;
            motor=controller;
            hands=contact;
            keeper=story.boiler.keeper;
            shelf=sleeve.position;
            fold=bird.position;
            for(int i=0;i<3;i++) sockets[i]=horns[i].position;
            retry=new Vector3(foot.position.x+1.89f,foot.position.y+.024f,sockets[2].z+.29f);
        }

        void Begin(Beat next)
        {
            Stage=next;
        }

        void Upper(bool on)
        {
            deck.enabled=rails.enabled=leftEnd.enabled=rightEnd.enabled=on;
        }

        public void Restore()
        {
            Begin(Beat.Dormant);
            time=fade=alarm=stairTime=ring=needle=Attention=replyTime=suspicion=0;
            Heard=0;
            Target=previous=sounding=-1;
            answer=-1;
            Upstairs=outward=sent=warned=returned=false;
            Prompt=null;
            Point=null;
            sleeve.position=shelf;
            foreach(var t in leaves) t.localPosition=Vector3.zero;
            for(int i=0;i<3;i++) swing[i]=0;
            Upper(false);
            air.Stop();
            lowerRail.enabled=true;
            foreach(var source in resonance) source.Stop();
            Pose(0);
        }

        void Patrol()
        {
            keeper.ResetRoute(new Vector3(head.position.x,head.position.y,Centre),true,
                laneCentre:head.position.x,raised:true,farLimit:4.17f);
            Target=-1;
            Attention=alarm=0;
            outward=true;
            warned=false;
        }

        // The sound and visible response come from the same outlet.
        void Call(int index)
        {
            sounding=index;
            sent=false;
            ring=.72f;
            story.Knock(sockets[index],0);
            resonance[index].Play();
            if(Stage==Beat.Listen)
            {
                Heard|=1<<index;
                answer=index==0 ? .14f : index==1 ? .74f : Interval;
            }
            else if(Stage==Beat.Distract)
            {
                suspicion=previous==index ? Mathf.Min(3,suspicion+1) : 0;
                previous=index;
                Target=index;
                Attention=22-3*suspicion;
                if(index==2 && suspicion>0) story.Say("He's watching the valve.",2);
            }
        }

        void Sound(float dt)
        {
            ring=Mathf.Max(0,ring-dt);
            if(!sent && sounding>=0 && ring<.49f)
            {
                sent=true;
                story.Latch(doors[sounding].position,.31f);
            }
            if(answer<0) return;
            answer-=dt;
            if(answer>0) return;
            answer=-1;
            ring=.66f;
            story.Knock(doors[sounding].position,sounding==2?1:0);
            if(sounding==0) resonance[0].Play();
            if(sounding==2)
            {
                story.Say("That pause...",1.72f);
            }
        }

        void Pose(float dt)
        {
            float pulse=0;
            for(int i=0;i<3;i++)
            {
                float vibration=sounding==i ? ring/.72f : 0;
                pulse=Mathf.Max(pulse,vibration);
                horns[i].position=sockets[i]+Vector3.up*(Mathf.Sin(time*41)*vibration*.026f);
                bool selected=Stage>=Beat.Open && i==2;
                bool searched=Target==i && Attention>0 && Mathf.Abs(keeper.Position.z-Outlet(i))<.36f;
                swing[i]=Mathf.MoveTowards(swing[i],selected?1:searched?.73f:0,dt*1.51f);
                doors[i].rotation=Quaternion.Euler(0,90+swing[i]*79,0);
                bool lit=selected || searched || vibration>.025f || i==1 && Stage<Beat.Distract;
                windows[i].gameObject.SetActive(lit);
                lights[i].intensity=lit ? 1.36f+vibration*2 : .24f;
            }
            float pressure=Stage<Beat.Distract ? 0 : Stage==Beat.Distract ? .43f : .83f;
            needle=Mathf.MoveTowards(needle,pressure,dt*.71f);
            pointer.rotation=Quaternion.Euler(0,90,63-140*needle+Mathf.Sin(time*27)*pulse*24);
            wheel.rotation=Quaternion.Euler(0,90,Mathf.Max(0,needle-.43f)*560);
            bird.position=fold+Vector3.up*(sounding==2?ring*.145f:0);
            mist.localScale=Stage<Beat.Distract ? new Vector3(1.63f,2.23f,1) : Vector3.zero;
            air.volume=Stage<Beat.Distract?.154f:.026f;
        }

        void Watch(Vector3 pos,float dt)
        {
            Attention=Mathf.Max(0,Attention-dt);
            if(Attention<=0) Target=-1;
            bool leaving=Stage>=Beat.Listen;
            float z=leaving ? Centre-3.31f : Target>=0 ? Outlet(Target) : Centre+(outward?3.71f:1.36f);
            bool close=Mathf.Abs(z-keeper.Position.z)<.19f;
            if(close && Target<0) outward=!outward;
            var goal=new Vector3(head.position.x,head.position.y,z);
            bool inspecting=close && Target>=0;
            keeper.Move(goal,inspecting?doors[Target].position:goal,close?0:Target>=0||leaving?1.46f:.84f,
                dt,inspecting?LanternKeeper.Motion.Inspect:LanternKeeper.Motion.Rounds);
            if(!Upstairs || leaving || Moving) return;
            float delta=pos.z-keeper.Position.z;
            bool running=motor.RunAmount>.28f;
            if(running && Target>=0)
            {
                Attention=0;
                Target=-1;
                outward=true;
            }
            bool low=motor.CrouchAmount>.64f;
            bool seen=Mathf.Abs(delta)<(delta*keeper.Forward.z>0 ? low?1.58f:2.49f : .98f);
            bool footfall=!low && !hands.Busy && pos.z<head.position.z-1.37f && motor.Velocity.magnitude>.64f;
            bool exposed=running || seen || footfall;
            alarm=Mathf.Clamp01(alarm+dt*(exposed ? running?2.19f:1.31f : -1.66f));
            if(!warned && alarm>.26f)
            {
                warned=true;
                story.Say("He heard me.",1.3f);
            }
            if(alarm<.07f) warned=false;
            if(alarm>=1 && !hands.Busy)
            {
                fade=1;
                story.Thud(keeper.Position,.83f);
            }
        }

        bool Offer(Vector3 where,string label,Keyboard keys,bool standing,System.Action onTouch)
        {
            Point=where;
            Prompt=standing ? "E    "+label : "Stand to reach";
            if(!standing || keys==null || !keys.eKey.wasPressedThisFrame) return false;
            hands.StartReach(where,onTouch,careful:true);
            return true;
        }

        // Align at each end before walking along the sixteen risers.
        bool Stair(Vector3 pos,Keyboard keys,bool standing)
        {
            Point=(Upstairs?head:foot).position+Vector3.up*.67f;
            Prompt=standing ? (Upstairs?"Space    Descend":"Space    Climb the stairs") : "Stand to use the stairs";
            if(!standing || keys==null || !keys.spaceKey.wasPressedThisFrame) return false;
            start=pos;
            lowerRail.enabled=false;
            Upper(false);
            stairTime=.001f;
            story.Latch(start,.22f);
            return true;
        }

        bool Traverse(float dt)
        {
            stairTime+=dt;
            float t=Mathf.Clamp01(stairTime/5.64f);
            float step=Mathf.InverseLerp(.19f,.86f,t);
            Vector3 a=foot.position+Vector3.up*.022f;
            Vector3 b=head.position+Vector3.up*.022f;
            var high=new Vector3(a.x,b.y,b.z);
            var from=Upstairs?high:a;
            var end=Upstairs?a:high;
            var mark=Vector3.Lerp(from,end,step);
            if(t<.19f) mark=Vector3.Lerp(start,from,Mathf.SmoothStep(0,1,t/.19f));
            if(t>.86f) mark=Vector3.Lerp(end,Upstairs?retry:b,Mathf.SmoothStep(0,1,(t-.86f)/.14f));
            float yaw=Upstairs?180:0;
            if(t>.86f) yaw=Upstairs?119:-90;
            motor.FollowContact(mark,yaw,dt,true);
            if(t==1)
            {
                stairTime=0;
                Upstairs=!Upstairs;
                Upper(Upstairs);
                lowerRail.enabled=true;
                alarm=0;
            }
            return true;
        }

        bool Catwalk(Vector3 pos,Keyboard keys,bool standing)
        {
            float distance=pos.z-wheel.position.z;
            if(Stage==Beat.Open && Mathf.Abs(distance)<1.01f)
                return Offer(wheel.position+Vector3.up*.07f,"Go through 023",keys,standing,()=>{
                    story.Latch(doors[2].position);
                    air.Stop();
                    foreach(var source in resonance) source.Stop();
                    Begin(Beat.Safe);
                });
            if(Stage==Beat.Distract && Mathf.Abs(distance)<.92f)
            {
                if(Target<0 || Target==2 || Mathf.Abs(keeper.Position.z-pos.z)<2.37f)
                {
                    Prompt="Draw him to another door";
                    return false;
                }
                return Offer(wheel.position,"Open the return valve",keys,standing,()=>{
                    story.Roll(wheel.position);
                    Attention=0;
                    Target=-1;
                    Begin(Beat.Listen);
                    story.Say("Now I can hear the other side.");
                });
            }
            if(pos.z>head.position.z-.92f) return Stair(pos,keys,standing);
            Prompt=Stage==Beat.Distract ? "C    Sneak to the valve" :
                Stage==Beat.Open ? "Find 023" : "Back down to the pipes";
            return false;
        }

        void Repair()
        {
            sleeve.position=joint.position;
            story.Latch(sleeve.position);
            story.Say("Someone took it off on purpose.");
            Begin(Beat.Distract);
            Call(2);
        }

        bool Lower(Vector3 pos,Keyboard keys,bool standing)
        {
            if(Stage==Beat.Split && Mathf.Abs(pos.z-shelf.z)<.85f)
                return Offer(shelf,"Take the brass sleeve",keys,standing,()=>{
                    story.Latch(shelf);
                    Begin(Beat.Carry);
                });
            if(Stage>=Beat.Distract && pos.z>=foot.position.z-.61f && pos.z<foot.position.z+.84f)
                return Stair(pos,keys,standing);
            if(Stage==Beat.Open)
            {
                Prompt="Follow the light upstairs";
                return false;
            }
            if(Stage==Beat.Reply) return false;
            for(int i=0;i<3;i++)
            {
                if(Mathf.Abs(pos.z-sockets[i].z)>.79f)continue;
                int line=i;
                var at=sockets[i]+Vector3.right*.684f;
                if(i==2 && Stage==Beat.Carry)
                    return Offer(at,"Refit the sleeve",keys,standing,Repair);
                if(i==2 && Stage==Beat.Split)
                {
                    Prompt="Missing sleeve    C    Under the stairs";
                    return false;
                }
                if(Stage==Beat.Listen && answer>=0) return false;
                if(Stage==Beat.Listen && Heard==7)
                {
                    Prompt=standing?"E    Replay     F    Answer":"Stand to reach";
                    Point=at;
                    if(standing && keys!=null && keys.fKey.wasPressedThisFrame)
                    {
                        if(i!=2)
                        {
                            hands.StartReach(at,()=>{
                                Call(line);
                                story.Say(line==0 ? "Just the metal." : "That's my own knock.",2);
                            },careful:true);
                            return true;
                        }
                        Begin(Beat.Reply);
                        hands.StartReach(at,careful:true);
                        Reply(0);
                        return true;
                    }
                    if(standing && keys!=null && keys.eKey.wasPressedThisFrame)
                    {
                        hands.StartReach(at,()=>Call(line),careful:true);
                        return true;
                    }
                    return false;
                }
                string label=Stage==Beat.Listen ? ((Heard & (1<<i))==0?"Test the echo":"Replay the knock") : "Knock into the pipe";
                return Offer(at,label,keys,standing,()=>Call(line));
            }
            if(pos.z>foot.position.z+.62f)
                Prompt=Stage==Beat.Split ? "C    Crawl to the service shelf" : "C    Crawl back to the horns";
            else if(Stage==Beat.Carry) Prompt="Find the pipe leaking steam";
            else if(Stage==Beat.Split) Prompt="Follow the hiss";
            else if(Stage==Beat.Distract) Prompt=Target>=0 && Target<2?"Take the stairs while he listens":"Draw him away from the valve";
            else if(Stage==Beat.Listen) Prompt=Heard==7?"Which one waited for me?":"Listen to all three pipes";
            return false;
        }

        void Reply(float dt)
        {
            // 023 answers the raised hand before Theo can touch the bell again.
            if(!returned)
            {
                returned=true;
                story.Knock(doors[2].position,1);
                story.Say("I hadn't knocked yet.",1.25f);
                sounding=2;
                ring=.7f;
                replyTime=Interval;
            }
            replyTime-=dt;
            if(replyTime<=0)
            {
                story.Knock(sockets[2],0);
                story.Say("I came back.",3.4f);
                ring=.72f;
                Begin(Beat.Open);
            }
        }

        void LateUpdate()
        {
            if(Stage==Beat.Carry)
                sleeve.position=motor.transform.position+new Vector3(.08f,.396f-.108f*motor.CrouchAmount,-.174f);
        }

        public bool Tick(Vector3 pos,Keyboard keys,bool standing,float dt,System.Action<Vector3> warp)
        {
            Prompt=null;
            Point=null;
            if(Stage==Beat.Dormant)
            {
                Begin(Beat.Split);
                Patrol();
                air.Play();
                story.Roll(leaves[0].position);
            }
            time+=dt;
            if(time<1.5f)
            {
                float width=Mathf.SmoothStep(0,1.93f,time/.91f);
                leaves[0].localPosition=Vector3.left*width;
                leaves[1].localPosition=Vector3.right*width;
            }
            if(fade>0)
            {
                float before=fade;
                fade=Mathf.Max(0,fade-dt);
                if(before>.5f && fade<=.5f)
                {
                    motor.ResetPose();
                    Upper(false);
                    Upstairs=false;
                    warp(retry);
                    Patrol();
                    story.Say("He follows the sound upstairs.");
                }
                return true;
            }
            if(Stage==Beat.Safe) return false;
            Sound(dt);
            if(Stage==Beat.Reply) Reply(dt);
            Watch(pos,dt);
            Pose(dt);
            if(fade>0) return true;
            if(Moving) return Traverse(dt);
            if(hands.Busy) return false;
            return Upstairs ? Catwalk(pos,keys,standing) : Lower(pos,keys,standing);
        }
    }
}
