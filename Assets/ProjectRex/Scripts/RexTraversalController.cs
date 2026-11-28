using HelixCity;
using UnityEngine;

namespace ProjectRex
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(CharacterController),typeof(MobileInputController))]
    public sealed class RexTraversalController : MonoBehaviour
    {
        public enum Mode { Grounded, SuperSprint, Charging, Airborne, AirDash, WallRun, WallExit, Rooftop, Landing }

        public Mode State { get; private set; }
        public event System.Action<Mode> StateChanged;
        public string WallBuilding => wall ? wall.BuildingId : null;
        public bool OnGround => controller && controller.isGrounded;
        public float HorizontalSpeed => horizontal.magnitude;
        public float VerticalSpeed => vertical;
        public float ChargeFraction => State==Mode.Charging ? Mathf.Clamp01(charge/Mathf.Max(.1f,tuning.chargeSeconds)) : 0;

        RexWorld world;
        RexTraversalTuning tuning;
        MobileInputController input;
        CharacterController controller;
        ThirdPersonCameraController orbit;
        RexTraversalEffects effects;
        Vector3 horizontal, dashDirection, wallNormal, roofAbove, roofInside;
        RexClimbable wall;
        float vertical, charge, dashRemaining, wallTime, landingTime, wallLock;
        bool dashSpent, armed, roofCrossing;
        readonly RaycastHit[] wallHits = new RaycastHit[12];
        readonly Collider[] roofHits = new Collider[16];

        public void Initialize(RexWorld map, RexTraversalTuning settings, ThirdPersonCameraController camera,
            RexTraversalEffects visuals)
        {
            world=map;
            tuning=settings;
            orbit=camera;
            effects=visuals;
            input.TraversalActions=true;
        }

        void Awake()
        {
            controller=GetComponent<CharacterController>();
            input=GetComponent<MobileInputController>();
        }

        public void ResetAt(Vector3 position)
        {
            controller.enabled=false;
            transform.position=position;
            controller.enabled=true;
            horizontal=Vector3.zero;
            vertical=charge=dashRemaining=wallTime=landingTime=wallLock=0;
            dashSpent=armed=roofCrossing=false;
            wall=null;
            Change(Mode.Airborne);
            if (effects) effects.Clear();
        }

        void Update()
        {
            if (world==null || !orbit || Time.deltaTime<=0) return;

            Vector3 forward=Vector3.ProjectOnPlane(orbit.transform.forward,Vector3.up).normalized;
            Vector3 right=Vector3.Cross(Vector3.up,forward);
            Vector3 intent=forward*input.Move.y+right*input.Move.x;
            float dt=Mathf.Min(Time.deltaTime,.05f);
            wallLock=Mathf.Max(0,wallLock-dt);
            if (input.Blocked)
            {
                charge=0;
                armed=false;
                horizontal=Vector3.zero;
                if (State==Mode.Charging) Change(Mode.Grounded);
                if (State==Mode.WallRun || State==Mode.Rooftop || State==Mode.AirDash) ReleaseWall(false);
            }

            Vector3 look=intent.sqrMagnitude>.04f ? intent.normalized : transform.forward;
            RaycastHit nearby=default;
            bool canWall=!input.Blocked && wallLock<=0 &&
                FindWall(look,tuning.wallReach,null,out nearby);
            input.TraversalLabel=State==Mode.WallRun ? "EXIT" : State==Mode.Rooftop ? "ROOF" :
                canWall ? "WALL" : !controller.isGrounded && !dashSpent ? "DASH" : "TRAVERSE";

            controller.stepOffset=controller.isGrounded && State is not (Mode.WallRun or Mode.Rooftop or Mode.AirDash) ? .32f : 0;
            if (State==Mode.Rooftop) StepRoof(dt);
            else if (State==Mode.WallRun) StepWall(dt);
            else if (State==Mode.AirDash) StepDash(dt);
            else StepLocomotion(intent,look,dt,canWall,nearby);

            input.JumpCharge=ChargeFraction;
            orbit.FieldOfViewBoost=State==Mode.SuperSprint ? Mathf.InverseLerp(8,tuning.superSprint,HorizontalSpeed)*10 :
                State==Mode.AirDash ? 7 : 0;
            orbit.TraversalLift=State is Mode.WallRun or Mode.Rooftop ? .27f : 0;
            if (effects) effects.SetMotion(State,HorizontalSpeed,controller.isGrounded);
        }

        void StepLocomotion(Vector3 intent, Vector3 look, float dt, bool canWall, RaycastHit hit)
        {
            bool grounded=controller.isGrounded;
            if (grounded)
            {
                wall=null;
                dashSpent=false;
                if (State is Mode.Airborne or Mode.WallExit)
                {
                    landingTime=vertical<-11 ? .24f : .10f;
                    if (effects && vertical<-11) effects.Land();
                }
                landingTime=Mathf.Max(0,landingTime-dt);
                vertical=-2;
                if (input.Jump && !input.Blocked)
                {
                    charge=0;
                    armed=true;
                }
                if (armed && input.Ascend) charge=Mathf.Min(charge+dt,tuning.chargeSeconds);
                if (armed && !input.Ascend)
                {
                    vertical=tuning.JumpSpeed(charge);
                    armed=false;
                    grounded=false;
                }
            }
            else
            {
                armed=false;
                landingTime=0;
            }

            if (input.Traversal && !input.Blocked)
            {
                if (canWall)
                {
                    BeginWall(hit);
                    return;
                }
                if (!grounded && !dashSpent)
                {
                    dashDirection=look;
                    dashRemaining=tuning.dashDistance;
                    dashSpent=true;
                    vertical=0;
                    Change(Mode.AirDash);
                    return;
                }
            }

            float amount=Mathf.Clamp01(intent.magnitude);
            float speed=tuning.GroundSpeed(amount,input.Sprint,input.Surge);
            if (grounded && armed) speed*=.25f;
            else if (grounded && landingTime>0) speed*=.56f;
            Vector3 target=intent.normalized*speed;
            float acceleration=amount<.03f ? tuning.braking : input.Surge ? tuning.superAcceleration : tuning.acceleration;
            if (grounded)
            {
                horizontal=Vector3.MoveTowards(horizontal,target,acceleration*dt);
                Change(armed ? Mode.Charging : landingTime>0 ? Mode.Landing :
                    input.Surge && amount>.52f && horizontal.magnitude>tuning.sprint ? Mode.SuperSprint : Mode.Grounded);
            }
            else
            {
                if (amount>.06f)
                {
                    float airSpeed=Mathf.Max(tuning.jog,horizontal.magnitude);
                    horizontal=Vector3.MoveTowards(horizontal,intent.normalized*(airSpeed*amount),11f*dt);
                }
                vertical=Mathf.Max(vertical-tuning.gravity*dt,-40);
                if (State!=Mode.WallExit || wallLock<=0) Change(Mode.Airborne);
            }

            Turn(grounded ? horizontal : intent,input.Surge ? 6 : 12,dt);
            Vector3 before=transform.position;
            CollisionFlags contacts=Move((horizontal+Vector3.up*vertical)*dt,horizontal);
            if ((contacts&CollisionFlags.Above)!=0 && vertical>0) vertical=0;
            if ((contacts&CollisionFlags.Sides)!=0)
                horizontal=Vector3.ProjectOnPlane(transform.position-before,Vector3.up)/dt;
            if (!grounded && (contacts&CollisionFlags.Below)!=0)
            {
                landingTime=vertical<-11 ? .24f : .10f;
                if (effects && vertical<-11) effects.Land();
                vertical=-2;
                dashSpent=false;
                Change(Mode.Landing);
            }
        }

        void StepDash(float dt)
        {
            float step=Mathf.Min(dashRemaining,tuning.dashDistance/Mathf.Max(.1f,tuning.dashSeconds)*dt);
            Vector3 before=transform.position;
            CollisionFlags flags=Move(dashDirection*step,dashDirection*tuning.dashDistance/Mathf.Max(.1f,tuning.dashSeconds));
            float distance=Vector3.Dot(transform.position-before,dashDirection);
            dashRemaining-=step;
            Turn(dashDirection,20,dt);
            if (dashRemaining<=.001f || distance<step*.80f || (flags&CollisionFlags.Sides)!=0)
            {
                horizontal=dashDirection*(distance<step*.80f ? 0 : tuning.jog);
                Change(Mode.Airborne);
            }
        }

        void BeginWall(RaycastHit hit)
        {
            wall=hit.collider.GetComponent<RexClimbable>();
            wallNormal=Vector3.ProjectOnPlane(hit.normal,Vector3.up).normalized;
            horizontal=Vector3.zero;
            vertical=tuning.wallSpeed;
            wallTime=tuning.wallSeconds;
            armed=false;
            Change(Mode.WallRun);
        }

        void StepWall(float dt)
        {
            if (input.Traversal || input.Jump || wallTime<=0 || !wall)
            {
                ReleaseWall(true);
                return;
            }

            wallTime-=dt;
            Turn(-wallNormal,18,dt);
            if (!FindWall(-wallNormal,tuning.wallReach,wall,out var contact))
            {
                if (BeginRoof()) return;
                ReleaseWall(true);
                return;
            }

            if (BeginRoof()) return;
            float gap=contact.distance-(controller.radius-.16f)+.025f;
            Vector3 cling=-wallNormal*Mathf.Clamp(gap,-.18f,.18f);
            Vector3 before=transform.position;
            CollisionFlags flags=Move(Vector3.up*(tuning.wallSpeed*dt)+cling,Vector3.zero);
            if ((flags&CollisionFlags.Above)!=0 || transform.position.y-before.y<tuning.wallSpeed*dt*.45f)
                ReleaseWall(false);
        }

        bool BeginRoof()
        {
            if (!wall || !wall.Surface) return false;
            float elevation=wall.Surface.bounds.max.y;
            Vector3 feet=transform.position;
            if (elevation-feet.y>.85f || feet.y-elevation>.80f) return false;

            Vector3 above=new Vector3(feet.x,elevation+.92f,feet.z);
            Vector3 inside=above-wallNormal*(controller.radius*2+.70f);
            if (!world.CollisionReady(inside) ||
                !Physics.Raycast(inside+Vector3.up*.15f,Vector3.down,out var support,1.45f,~0,QueryTriggerInteraction.Ignore) ||
                support.collider!=wall.Surface || support.normal.y<.75f ||
                !Fits(above) || !Fits(inside) || !Fits((above+inside)*.5f))
                return false;

            roofAbove=above;
            roofInside=inside;
            roofCrossing=false;
            Change(Mode.Rooftop);
            return true;
        }

        void StepRoof(float dt)
        {
            if (!wall || !world.CollisionReady(roofInside))
            {
                ReleaseWall(false);
                return;
            }
            Vector3 target=roofCrossing ? roofInside : roofAbove;
            Vector3 step=Vector3.MoveTowards(transform.position,target,5.5f*dt)-transform.position;
            Vector3 before=transform.position;
            Move(step,roofCrossing ? -wallNormal*5.5f : Vector3.zero);
            if ((transform.position-target).sqrMagnitude<.0064f)
            {
                if (!roofCrossing) roofCrossing=true;
                else
                {
                    vertical=-1;
                    horizontal=Vector3.zero;
                    wall=null;
                    Change(Mode.Airborne);
                }
            }
            else if ((transform.position-before).sqrMagnitude<step.sqrMagnitude*.16f) ReleaseWall(false);
        }

        void ReleaseWall(bool push)
        {
            if (wall) horizontal=push?wallNormal*4.8f:Vector3.zero;
            else horizontal=Vector3.zero;
            vertical=push?4:Mathf.Min(0,vertical);
            wallLock=.48f;
            wall=null;
            Change(Mode.WallExit);
        }

        bool FindWall(Vector3 direction, float reach, RexClimbable required, out RaycastHit contact)
        {
            contact=default;
            int count=Physics.SphereCastNonAlloc(transform.position+Vector3.up*.58f,.16f,direction,wallHits,
                reach,~0,QueryTriggerInteraction.Ignore);
            float closest=reach+.01f;
            for (int i=0;i<count;i++)
            {
                var hit=wallHits[i];
                if (!hit.collider || hit.collider.transform.IsChildOf(transform) || hit.distance>=closest) continue;
                closest=hit.distance;
                contact=hit;
            }
            if (!contact.collider || Mathf.Abs(contact.normal.y)>.19f || Vector3.Dot(contact.normal,direction)>-.6f)
                return false;
            var surface=contact.collider.GetComponent<RexClimbable>();
            return surface && (!required || surface==required);
        }

        bool Fits(Vector3 feet)
        {
            float radius=controller.radius*.92f;
            Vector3 lower=feet+Vector3.up*radius, upper=feet+Vector3.up*(controller.height-radius);
            int count=Physics.OverlapCapsuleNonAlloc(lower,upper,radius,roofHits,~0,QueryTriggerInteraction.Ignore);
            if (count==roofHits.Length) return false;
            for (int i=0;i<count;i++)
                if (!roofHits[i].transform.IsChildOf(transform)) return false;
            return true;
        }

        CollisionFlags Move(Vector3 movement, Vector3 prediction)
        {
            world.PredictTraversal(transform.position+prediction*.72f);
            Vector3 next=transform.position+movement;
            if (!world.CollisionReady(next))
            {
                world.PredictTraversal(next);
                horizontal=Vector3.zero;
                return controller.Move(Vector3.up*Mathf.Min(0,movement.y));
            }
            return controller.Move(movement);
        }

        void Turn(Vector3 direction, float rate, float dt)
        {
            if (direction.sqrMagnitude>.04f)
                transform.rotation=Quaternion.Slerp(transform.rotation,Quaternion.LookRotation(direction),1-Mathf.Exp(-rate*dt));
        }

        void Change(Mode next)
        {
            if (State==next) return;
            State=next;
            StateChanged?.Invoke(next);
        }
    }
}
