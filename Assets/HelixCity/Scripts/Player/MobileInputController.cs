using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.EnhancedTouch;
using Touch = UnityEngine.InputSystem.EnhancedTouch.Touch;
namespace HelixCity
{
    [DefaultExecutionOrder(-100)]
    public sealed class MobileInputController : MonoBehaviour
    {
        public Vector2 Move { get; private set; }
        public Vector2 Look { get; private set; }
        public bool Sprint { get; private set; }
        public bool Jump { get; private set; }
        public bool Ascend { get; private set; }
        public bool Blocked { get; set; }
        public bool TraversalActions { get; set; }
        public bool Surge { get; private set; }
        public bool Traversal { get; private set; }
        public string TraversalLabel { get; set; } = "TRAVERSE";
        [Range(48,180)] public float stickRadius = 80;
        [Range(.65f,1.5f)] public float actionScale = 1;
        [Range(0,70)] public float actionRightInset = 20;
        [Range(0,70)] public float actionBottomInset = 20;
        public float JumpCharge { get; set; }
        [Range(.04f,.35f)] public float lookSensitivity = .12f;
        int jumpFinger = -1;
        int lookFinger = -1;
        int sprintMode;
        Vector2 origin;
        int stick = -1;
        bool uiJump;
        bool uiSprint;
#if UNITY_EDITOR
        bool automatedInput;
        Vector2 automatedMove;
        bool automatedJump, automatedHold, automatedSprint, automatedSurge, automatedTraversal;
#endif
        public void QueueJump() => uiJump = true;
        public void ToggleSprint() => uiSprint = !uiSprint;
#if UNITY_EDITOR
        public void SetAutomatedInput(Vector2 move, bool jump = false)
        {
            automatedInput = true;
            automatedMove = Vector2.ClampMagnitude(move, 1);
            automatedJump |= jump;
        }
        public void SetAutomatedTraversal(Vector2 move, bool holdJump = false,
            bool sprint = false, bool surge = false, bool traversal = false)
        {
            SetAutomatedInput(move,holdJump && !automatedHold);
            automatedHold = holdJump;
            automatedSprint = sprint;
            automatedSurge = surge;
            automatedTraversal |= traversal;
        }

        public void ClearAutomatedInput()
        {
            automatedInput = false;
            automatedMove = Vector2.zero;
            automatedJump = automatedHold = automatedSprint = automatedSurge = automatedTraversal = false;
        }
#endif
        void OnEnable() => EnhancedTouchSupport.Enable();
        void OnDisable() => EnhancedTouchSupport.Disable();
        void Update()
        {
            if (Blocked)
            {
                Move = Look = Vector2.zero;
                Sprint = Jump = Ascend = Surge = Traversal = uiJump = false;
                stick = jumpFinger = lookFinger = -1;
                return;
            }
            Move=Vector2.zero; Look=Vector2.zero; Ascend=uiJump; Jump=uiJump; uiJump=false;
            Sprint=TraversalActions ? sprintMode==1 : uiSprint;
            Surge=TraversalActions && sprintMode==2;
            Traversal=false;
            var kb=Keyboard.current;
            if(kb!=null) {
                Move=new Vector2((kb.dKey.isPressed?1:0)-(kb.aKey.isPressed?1:0),(kb.wKey.isPressed?1:0)-(kb.sKey.isPressed?1:0));
                Ascend |= kb.spaceKey.isPressed; Jump |= kb.spaceKey.wasPressedThisFrame; Sprint |= kb.leftShiftKey.isPressed;
                Surge |= TraversalActions && kb.leftCtrlKey.isPressed;
                Traversal |= TraversalActions && kb.eKey.wasPressedThisFrame;
                if (TraversalActions && kb.leftAltKey.isPressed && !Sprint && !Surge) Move=Move.normalized*.48f;
            }
            if(Mouse.current!=null && Mouse.current.rightButton.isPressed) Look=Mouse.current.delta.ReadValue()*lookSensitivity;
            if (TraversalActions) ReadTraversalTouches();
            else ReadLegacyTouches();
#if UNITY_EDITOR
            if (automatedInput)
            {
                Move = automatedMove;
                Jump = automatedJump;
                if (TraversalActions)
                {
                    Ascend = automatedHold;
                    Sprint = automatedSprint;
                    Surge = automatedSurge;
                    Traversal = automatedTraversal;
                }
                automatedJump = automatedTraversal = false;
            }
#endif
            Move=Vector2.ClampMagnitude(Move,1);
        }

        void ReadLegacyTouches()
        {
            bool found=false;
            foreach(var t in Touch.activeTouches)
            {
                if(t.phase==UnityEngine.InputSystem.TouchPhase.Began && t.screenPosition.x<Screen.width*.4f && t.screenPosition.y<Screen.height*.65f && stick<0) { stick=t.touchId; origin=t.screenPosition; }
                if(t.touchId==stick) { found=true; Move=Vector2.ClampMagnitude((t.screenPosition-origin)/stickRadius,1); }
                else if(t.screenPosition.x>Screen.width*.4f && t.screenPosition.x<Screen.width-160 && t.screenPosition.y<Screen.height-70) Look+=t.delta*lookSensitivity;
            }
            if(!found) stick=-1;
        }

        Rect ActionRect(int index)
        {
            Rect safe = Screen.safeArea;
            float size = Mathf.Min(92*actionScale,safe.height*.22f);
            float left = safe.xMax-actionRightInset-size;
            float bottom = Screen.height-safe.yMin-actionBottomInset;
            return new Rect(left,bottom-size-index*(size+8),size,size);
        }

        void ReadTraversalTouches()
        {
            bool hasStick=false, hasJump=false, hasLook=false;
            foreach (var touch in Touch.activeTouches)
            {
                if (touch.phase is UnityEngine.InputSystem.TouchPhase.Ended or UnityEngine.InputSystem.TouchPhase.Canceled)
                    continue;

                Vector2 point=touch.screenPosition;
                if (touch.phase==UnityEngine.InputSystem.TouchPhase.Began)
                {
                    var gui=new Vector2(point.x,Screen.height-point.y);
                    if (ActionRect(0).Contains(gui) && jumpFinger<0) { jumpFinger=touch.touchId; Jump=true; }
                    else if (ActionRect(1).Contains(gui))
                    {
                        sprintMode=(sprintMode+1)%3;
                        Sprint=sprintMode==1;
                        Surge=sprintMode==2;
                    }
                    else if (ActionRect(2).Contains(gui)) Traversal=true;
                    else if (point.x<Screen.width*.45f && point.y<Screen.height*.65f && stick<0)
                    {
                        stick=touch.touchId;
                        origin=point;
                    }
                    else if (point.x>Screen.width*.45f && point.x<ActionRect(0).x && point.y<Screen.height*.83f && lookFinger<0)
                        lookFinger=touch.touchId;
                }

                if (touch.touchId==stick) { hasStick=true; Move=(point-origin)/stickRadius; }
                if (touch.touchId==jumpFinger) { hasJump=true; Ascend=true; }
                if (touch.touchId==lookFinger) { hasLook=true; Look+=touch.delta*lookSensitivity; }
            }
            if (!hasStick) stick=-1;
            if (!hasJump) jumpFinger=-1;
            if (!hasLook) lookFinger=-1;
        }

        void OnGUI()
        {
            if(!Application.isMobilePlatform || Blocked) return;
            GUI.Box(new Rect(35,Screen.height-170,130,130),"MOVE");
            if(stick>=0) GUI.Box(new Rect(origin.x+Move.x*60-20,Screen.height-origin.y-Move.y*60-20,40,40),"●");
            if (TraversalActions)
            {
                var jump=ActionRect(0);
                GUI.Box(jump,JumpCharge>.96f?"RELEASE":"JUMP");
                if (JumpCharge>0)
                {
                    Color previous=GUI.color;
                    GUI.color=new Color(.91f,.42f,.25f,.86f);
                    GUI.DrawTexture(new Rect(jump.x+7,jump.yMax-11,(jump.width-14)*JumpCharge,4),Texture2D.whiteTexture);
                    GUI.color=previous;
                }
                GUI.Box(ActionRect(1),sprintMode==2?"SUPER":sprintMode==1?"SPRINT":"JOG");
                GUI.Box(ActionRect(2),TraversalLabel);
                return;
            }
            if(GUI.RepeatButton(new Rect(Screen.width-145,Screen.height-110,125,80),"JUMP")) QueueJump();
            if(GUI.Button(new Rect(Screen.width-145,Screen.height-200,125,70),Sprint?"SPRINT ON":"SPRINT")) ToggleSprint();
        }
    }
}
