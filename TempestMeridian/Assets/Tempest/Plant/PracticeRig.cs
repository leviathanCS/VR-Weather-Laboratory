using UnityEngine;

namespace Tempest
{
    public sealed partial class Station
    {
        Transform practice,practiceTrack,practiceHandle,practiceDial;
        const float LessonTravel=.106f,PracticeRadius=.074f,LessonTurn=46;
        Vector3 lessonStart,lessonRim;
        float lessonAngle,lessonDialStart;
        bool TeachingGrip=>ControllerLessonActive&&(lessonStep==1||lessonStep==2);
        int PracticeId=>lessonStep==1?SurfaceId.PracticeBar:SurfaceId.PracticeDial;
        Transform PracticeTool=>lessonStep==1?practiceHandle:practiceDial;

        // A self-contained pair of mechanisms. Their moving meshes are also
        // the contact surfaces and never set values on the live station.
        void BuildTrainingControls()
        {
            var f=guideParts.Part("Controller practice",Vector3.zero,SurfaceId.None);
            practice=f.Root;
            var slide=f.Part("Travel",Vector3.zero,SurfaceId.Solid);practiceTrack=slide.Root;
            Vector3 x=Vector3.right,y=Vector3.up,z=Vector3.forward;
            slide.Box(-z*.012f,new Vector3(.126f,.187f,.02f),0x293F50);
            slide.Box(-z*.024f,new Vector3(.042f,.155f,.009f),0x091823);
            for(int i=-1;i<=1;i+=2)
            {
                slide.Rod(x*i*.053f-y*.069f-z*.029f,x*i*.053f+y*.069f-z*.029f,.006f,0x93ADB9);
                slide.Box(y*i*.078f-z*.025f,new Vector3(.08f,.007f,.004f),i==1?0xFFBD32:0x55EDB4,true);
            }
            var lever=slide.Part("Practice lever",Vector3.zero,SurfaceId.PracticeBar);
            practiceHandle=lever.Root;
            lever.Rod(-x*.104f,x*.104f,.026f,0xF5AE31);
            lever.Rod(z*.089f-x*.099f,z*.089f+x*.099f,.012f,0xAABCC4);
            foreach(int s in new[]{-1,1})
            {
                var joint=x*s*.099f;
                lever.Rod(joint+z*.089f,joint,.011f,0xAABCC4);
                lever.Rod(x*s*.094f,x*s*.108f,.029f,0x324D61);
            }
            var wheel=f.Part("Practice valve",Vector3.zero,SurfaceId.PracticeDial);
            practiceDial=wheel.Root;
            wheel.Rod(z*.096f,Vector3.zero,.018f,0x728F9C);
            wheel.Rod(z*.008f,-z*.018f,.024f,0x385166);
            for(int i=0;i<3;i++)
            {
                var a=Quaternion.AngleAxis(i*120,z)*y;
                wheel.Rod(Vector3.zero,PracticeRadius*a,.008f,0x9AB5C4);
            }
            wheel.Ring(Vector3.zero,z,PracticeRadius,.016f,0xEFAA32);
            wheel.Rod(PracticeRadius*y-z*.014f,PracticeRadius*y-z*.018f,.009f,0xEBFCFF,true);
            practice.gameObject.SetActive(false);
        }

        void PlaceTrainer()
        {
            if(!practice)return;
            if(practice.gameObject.activeSelf!=TeachingGrip)practice.gameObject.SetActive(TeachingGrip);
            if(!TeachingGrip)return;
            bool bar=lessonStep==1;
            practiceTrack.gameObject.SetActive(bar);
            practiceDial.gameObject.SetActive(!bar);
            practice.SetPositionAndRotation(hud.TransformPoint(new Vector3(-194,-8,0)),hud.rotation);
            float scale=hud.lossyScale.x*(xr?1760:1470);
            practice.localScale=Vector3.one*scale;
            practiceHandle.localPosition=new Vector3(0,(.5f-lessonProgress)*LessonTravel,-.114f);
            practiceDial.localPosition=Vector3.back*.105f;
            practiceDial.localRotation=Quaternion.AngleAxis(-LessonTurn*lessonProgress,Vector3.forward);
        }
        void ClearPractice()
        {
            lessonHand=-1;lessonProgress=lessonAngle=lessonDialStart=0;
            foreach(var h in hands)
            {
                if(h.Down)h.WaitRelease=true;
                h.GripWindow=0;h.ScreenReady=false;
            }
        }
        // Contact near the rim permits either a circular sweep or a wrist
        // rotation. A motion in empty space or a held trigger never qualifies.
        void PracticeGrip(Hand h,int side,float grip)
        {
            if(lessonHand>=0&&!hands[lessonHand].Active)ClearPractice();
            if(lessonHand<0&&h.AcceptContact&&h.Reaches(PracticeId,.007f))
            {
                lessonStart=h.Palm;lessonWrist=h.RawRotation;
                lessonHand=side;h.GripWindow=0;h.Pulse(.26f,.032f);
                if(lessonStep==1)SampleReach(h.Palm+practice.forward*.105f*practice.lossyScale.x,true);
                else
                {
                    lessonRim=Vector3.ProjectOnPlane(h.RawIndex-practiceDial.position,practice.forward);
                    if(lessonRim.sqrMagnitude<.00012f)lessonRim=practice.up*PracticeRadius*practice.lossyScale.x;
                    lessonAngle=Vector3.SignedAngle(practice.up,lessonRim,practice.forward);
                }
                refresh=0;
            }
            if(lessonHand!=side)return;
            if(grip<.29f){ClearPractice();PlaceTrainer();refresh=0;return;}
            var move=h.Palm-lessonStart;
            if(move.sqrMagnitude>.0784f){ClearPractice();PlaceTrainer();return;}
            if(lessonStep==1)
                lessonProgress=Mathf.Clamp01(-Vector3.Dot(move,practice.up)/(LessonTravel*practice.lossyScale.x));
            else
            {
                var spin=h.RawRotation*Quaternion.Inverse(lessonWrist);
                float z=Vector3.Dot(new Vector3(spin.x,spin.y,spin.z),practice.forward);
                float twist=-Mathf.DeltaAngle(0,2*Mathf.Atan2(z,spin.w)*Mathf.Rad2Deg);
                Vector3 arc=lessonRim+Vector3.ProjectOnPlane(move,practice.forward);
                float turn=arc.magnitude>.46f*lessonRim.magnitude?
                    -Vector3.SignedAngle(lessonRim,arc,practice.forward):0;
                lessonProgress=Mathf.Clamp01(Mathf.Max(twist,Mathf.Abs(turn)<116?turn:0)/LessonTurn);
            }
            PlaceTrainer();refresh=0;
        }
        bool WrapPractice(Hand h)
        {
            if(!TeachingGrip||lessonHand<0||hands[lessonHand]!=h)return false;
            bool bar=lessonStep==1;
            var p=PracticeTool.position;
            var q=practice.rotation;
            float size=practice.lossyScale.x;
            if(bar)p+=practice.right*Mathf.Clamp(Vector3.Dot(lessonStart-p,practice.right),-.026f*size,.026f*size);
            else
            {
                q=practiceDial.rotation*Quaternion.AngleAxis(lessonAngle,Vector3.forward);
                p+=q*Vector3.up*(PracticeRadius*size);
            }
            Grasp(h,p,q*Quaternion.Euler(-24,0,0),size*(bar?.026f:.016f));
            return true;
        }

        bool PracticeMouse(Ray ray,bool down,bool pressed)
        {
            if(xr||!TeachingGrip)return false;
            if(!down)
            {
                if(lessonHand<0)return false;
                ClearPractice();PlaceTrainer();refresh=0;return true;
            }
            bool bar=lessonStep==1;
            var plane=new Plane(-practice.forward,PracticeTool.position);
            if(!plane.Raycast(ray,out float d))return false;
            var pos=practice.InverseTransformPoint(ray.GetPoint(d));
            if(lessonHand<0)
            {
                if(!pressed)return false;
                if(bar?(Mathf.Abs(pos.x)>.10f||Mathf.Abs(pos.y-LessonTravel*.5f)>.039f):
                    Mathf.Abs(((Vector2)pos).magnitude-PracticeRadius)>.034f)return false;
                lessonHand=1;lessonStart=pos;lessonDialStart=Mathf.Atan2(pos.y,pos.x)*Mathf.Rad2Deg;
            }
            lessonProgress=Mathf.Clamp01(bar?(lessonStart.y-pos.y)/LessonTravel:
                Mathf.DeltaAngle(Mathf.Atan2(pos.y,pos.x)*Mathf.Rad2Deg,lessonDialStart)/LessonTurn);
            PlaceTrainer();refresh=0;
            if(lessonProgress>=1)LessonButton(201);
            return true;
        }
    }
}
