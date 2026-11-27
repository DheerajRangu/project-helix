using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.EnhancedTouch;
using Touch = UnityEngine.InputSystem.EnhancedTouch.Touch;
namespace HelixCity
{
    public sealed class MobileInputController : MonoBehaviour
    {
        public Vector2 Move { get; private set; }
        public Vector2 Look { get; private set; }
        public bool Sprint { get; private set; }
        public bool Jump { get; private set; }
        public bool Ascend { get; private set; }
        public bool Blocked { get; set; }
        Vector2 origin;
        int stick = -1;
        bool uiJump;
        bool uiSprint;
#if UNITY_EDITOR
        bool automatedInput;
        Vector2 automatedMove;
        bool automatedJump;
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
        public void ClearAutomatedInput()
        {
            automatedInput = false;
            automatedMove = Vector2.zero;
            automatedJump = false;
        }
#endif
        void OnEnable() => EnhancedTouchSupport.Enable();
        void OnDisable() => EnhancedTouchSupport.Disable();
        void Update()
        {
            if (Blocked)
            {
                Move = Look = Vector2.zero;
                Sprint = Jump = Ascend = uiJump = false;
                stick = -1;
                return;
            }
            Move=Vector2.zero; Look=Vector2.zero; Ascend=uiJump; Jump=uiJump; uiJump=false; Sprint=uiSprint;
            var kb=Keyboard.current;
            if(kb!=null) {
                Move=new Vector2((kb.dKey.isPressed?1:0)-(kb.aKey.isPressed?1:0),(kb.wKey.isPressed?1:0)-(kb.sKey.isPressed?1:0));
                Ascend |= kb.spaceKey.isPressed; Jump |= kb.spaceKey.wasPressedThisFrame; Sprint |= kb.leftShiftKey.isPressed;
            }
            if(Mouse.current!=null && Mouse.current.rightButton.isPressed) Look=Mouse.current.delta.ReadValue()*.12f;
            bool found=false;
            foreach(var t in Touch.activeTouches)
            {
                if(t.phase==UnityEngine.InputSystem.TouchPhase.Began && t.screenPosition.x<Screen.width*.4f && t.screenPosition.y<Screen.height*.65f && stick<0) { stick=t.touchId; origin=t.screenPosition; }
                if(t.touchId==stick) { found=true; Move=Vector2.ClampMagnitude((t.screenPosition-origin)/80f,1); }
                else if(t.screenPosition.x>Screen.width*.4f && t.screenPosition.x<Screen.width-160 && t.screenPosition.y<Screen.height-70) Look+=t.delta*.12f;
            }
#if UNITY_EDITOR
            if (automatedInput)
            {
                Move = automatedMove;
                Jump |= automatedJump;
                automatedJump = false;
            }
#endif
            if(!found) stick=-1;
            Move=Vector2.ClampMagnitude(Move,1);
        }
        void OnGUI()
        {
            if(!Application.isMobilePlatform || Blocked) return;
            GUI.Box(new Rect(35,Screen.height-170,130,130),"MOVE");
            if(stick>=0) GUI.Box(new Rect(origin.x+Move.x*60-20,Screen.height-origin.y-Move.y*60-20,40,40),"●");
            if(GUI.RepeatButton(new Rect(Screen.width-145,Screen.height-110,125,80),"JUMP")) QueueJump();
            if(GUI.Button(new Rect(Screen.width-145,Screen.height-200,125,70),Sprint?"SPRINT ON":"SPRINT")) ToggleSprint();
        }
    }
}
