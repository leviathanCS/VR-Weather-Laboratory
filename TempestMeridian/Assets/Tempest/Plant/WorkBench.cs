using UnityEngine;
using UnityEngine.SceneManagement;
using static Tempest.RainTrial;

namespace Tempest
{
    // A placed object is local to the current station visit. A saved purchase
    // remains in its case until it is actually installed, even after a restart.
    public sealed partial class RainTrial
    {
        internal const int SalesSample=Market+1;
        internal struct Placement
        {
            public bool Active;
            public Vector3 Position;
            public Quaternion Rotation;
        }
        internal readonly Placement[] Placed=new Placement[SalesSample+1];
        internal Quaternion HeldTilt=Quaternion.identity;
        public static bool Detachable(int id)=>id==Cartridge||id==Cell||id==Cool||id==Spare||id==Unit;
        internal bool AtRest(int id)=>id>=0&&id<Placed.Length&&Placed[id].Active;
        internal Quaternion PartRotation(int id)=>Moving==id?HeldTilt:AtRest(id)?Placed[id].Rotation:Quaternion.identity;
    }

    // Only loose parts need rigid bodies. A separate scene lets us stop the
    // clock on the tablet and run the very same fixed steps in the VR tests.
    // Coordinates in each lane are those of its bench, before the bay rotation.
    sealed class WorkBench : System.IDisposable
    {
        internal static readonly Vector3 Top=new Vector3(-.57f,.676f,-.421f);
        internal static readonly Vector3 Size=new Vector3(1.81f,.043f,.454f);
        internal static readonly Vector3 Ledge=new Vector3(0,.75f,-.64f);
        internal static readonly Vector3 LedgeSize=new Vector3(3.045f,.084f,.508f);
        const float Step=1f/90f;
        readonly Scene scene;
        readonly PhysicsScene physics;
        readonly Rigidbody[] parts=new Rigidbody[SalesSample+1];
        readonly PhysicsMaterial mat;
        RainTrial owner;
        float remainder;
        static Vector3 Lane(int id)=>Vector3.right*(id==SalesSample?16:id==Unit?8:0);
        GameObject Node(string name,Vector3 position)
        {
            var o=new GameObject(name){hideFlags=HideFlags.DontSave};
            SceneManager.MoveGameObjectToScene(o,scene);
            o.transform.position=position;
            return o;
        }
        static void Box(GameObject o,Vector3 p,Vector3 size)
        {
            var b=o.AddComponent<BoxCollider>();b.center=p;b.size=size;b.contactOffset=.0016f;
        }
        public WorkBench(string ownerId)
        {
            scene=SceneManager.CreateScene("Meridian parts "+ownerId,new CreateSceneParameters(LocalPhysicsMode.Physics3D));
            physics=scene.GetPhysicsScene();
            mat=new PhysicsMaterial("Workbench grip"){bounciness=.16f,staticFriction=.72f,dynamicFriction=.56f};
            for(int i=0;i<3;i++)
            {
                var room=Node("Drop surfaces",Vector3.right*(8*i));
                Box(room,new Vector3(0,-.045f,-1),new Vector3(5,.1f,4));
                // Stops at the back and the limits of the immediate work area.
                Box(room,new Vector3(0,1.35f,.2f),new Vector3(5,2.7f,.4f));
                if(i==0)
                {
                    Box(room,Top,Size);
                    Box(room,new Vector3(-1.095f,1.33f,-.06f),new Vector3(.73f,1.36f,.134f));
                    foreach(int part in new[]{Cartridge,Cell,Cool,Lead,Spare})
                        Box(room,Base(part)+new Vector3(0,-.128f,.049f),new Vector3(.232f,.022f,.14f));
                    Box(room,new Vector3(-.04f,.755f,-.181f),new Vector3(1.107f,.095f,.314f));
                    for(int j=-1;j<2;j+=2)
                        Box(room,new Vector3(-.04f+j*.525f,1.30f,-.168f),new Vector3(.065f,1.061f,.245f));
                }
                else
                {
                    Box(room,Ledge,LedgeSize);
                    Box(room,new Vector3(0,.39f,-.414f),new Vector3(2.98f,.77f,.41f));
                    if(i==1)
                    {
                        Box(room,new Vector3(-.73f,1.043f,-.092f),new Vector3(.917f,.112f,.526f));
                        for(int j=-1;j<=1;j+=2)
                            Box(room,new Vector3(-.73f+j*.434f,1.256f,-.088f),new Vector3(.056f,.327f,.509f));
                    }
                    else
                    {
                        Box(room,new Vector3(0,1.522f,-.18f),new Vector3(3.02f,1.46f,.382f));
                        for(int j=0;j<2;j++)
                            Box(room,new Vector3(-.495f,1.71f-j*.53f,-.486f),new Vector3(1.9f,.045f,.341f));
                        Box(room,new Vector3(-.501f,.891f,-.482f),new Vector3(1.891f,.232f,.31f));
                        Box(room,new Vector3(.956f,1,-.48f),new Vector3(.884f,.388f,.287f));
                        Box(room,new Vector3(.956f,1.205f,-.492f),new Vector3(.409f,.046f,.409f));
                    }
                }
            }
        }
        Rigidbody Create(int id)
        {
            var piece=Node("Loose part "+id,Lane(id)+Vector3.up*3);
            var b=piece.AddComponent<Rigidbody>();
            if(id==Cartridge||id==Cool)
            {
                // Rounded rims keep a rolling cartridge above the floor.
                var shaft=piece.AddComponent<CapsuleCollider>();
                shaft.radius=.052f;shaft.height=.218f;
                for(int s=-1;s<=1;s+=2)
                {
                    var end=piece.AddComponent<CapsuleCollider>();
                    end.direction=0;end.height=.103f;end.radius=.028f;
                    end.center=Vector3.up*(s*.081f);
                    var rim=piece.AddComponent<SphereCollider>();
                    rim.center=Vector3.up*(s*.052f);rim.radius=.057f;
                }
            }
            else if(id==Cell||id==Spare)
            {
                Box(piece,new Vector3(0,0,-.007f),new Vector3(.161f,.172f,.141f));
                Box(piece,Vector3.up*.096f,new Vector3(.109f,.028f,.055f));
            }
            else
            {
                float scale=id==Unit?1:.70f;
                Box(piece,new Vector3(0,-.106f,0)*scale,new Vector3(.436f,.04f,.171f)*scale);
                Box(piece,Vector3.zero,new Vector3(.374f,.202f,.18f)*scale);
                Box(piece,ServiceBay.ModuleGrip*scale,new Vector3(.214f,.054f,.054f)*scale);
            }
            foreach(var c in piece.GetComponents<Collider>()){c.sharedMaterial=mat;c.contactOffset=.0016f;}
            b.mass=id==Unit?2.3f:id==Cartridge?.32f:.82f;
            b.angularDamping=1.6f;b.linearDamping=.16f;b.maxDepenetrationVelocity=.72f;
            b.collisionDetectionMode=CollisionDetectionMode.ContinuousDynamic;
            return b;
        }
        void Bind(RainTrial t)
        {
            if(owner==t)return;
            foreach(var b in parts)if(b)b.gameObject.SetActive(false);
            remainder=0;owner=t;
        }
        public void Take(int id)
        {
            if(parts[id])parts[id].gameObject.SetActive(false);
        }
        public void Drop(RainTrial t,int id,Vector3 at,Quaternion rotation,Vector3 speed,Vector3 spin)
        {
            Bind(t);
            var b=parts[id];
            if(!b)b=parts[id]=Create(id);
            b.gameObject.SetActive(true);
            b.position=Lane(id)+at;b.rotation=rotation;
            b.linearVelocity=Vector3.ClampMagnitude(speed,1.05f);
            b.angularVelocity=Vector3.ClampMagnitude(spin,5.1f);
            b.WakeUp();
            t.Placed[id]=new Placement{Active=true,Position=at,Rotation=rotation};
        }
        public void Advance(RainTrial t,float dt)
        {
            Bind(t);
            if(dt<=0)return;
            bool moving=false;
            for(int id=0;id<parts.Length;id++)
            {
                var b=parts[id];if(!b||!b.gameObject.activeSelf)continue;
                if(!t.AtRest(id)||t.Moving==id){Take(id);continue;}
                if(!b.IsSleeping())moving=true;
            }
            if(!moving){remainder=0;return;}
            remainder+=Mathf.Min(dt,.15f);
            while(remainder>=Step){physics.Simulate(Step);remainder-=Step;}
            for(int id=0;id<parts.Length;id++)
            {
                var b=parts[id];if(!b||!b.gameObject.activeSelf)continue;
                var p=b.position-Lane(id);
                // A part knocked beyond the playable aisle goes back to its
                // cradle. A normal floor drop stays exactly where it landed.
                if(Mathf.Abs(p.x)>2.02f||p.z< -2.05f||p.z>.16f||p.y<-.18f)
                {
                    Take(id);t.Placed[id]=default;continue;
                }
                t.Placed[id].Position=p;t.Placed[id].Rotation=b.rotation;
            }
        }
        public void Dispose()
        {
            if(scene.IsValid()&&scene.isLoaded&&SceneManager.sceneCount>1)SceneManager.UnloadSceneAsync(scene);
            if(mat)Object.Destroy(mat);
        }
    }

    public sealed partial class Station
    {
        WorkBench workBench;
        WorkBench PhysicsBench=>workBench??=new WorkBench(GetEntityId().ToString());
    }
}
