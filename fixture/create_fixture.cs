using System.Numerics;
using PicoGK;

namespace Coding4Engineers
{
    public class FixtureMakerApp
    {
        public static void Run()
        {
            Fixture.BasePlate       oBase = new(new Vector2(),1,1);

            // ~~ Import the STL from a File in the location X ~~
            Mesh mshSmall = Mesh.mshFromStlFile("../../../STLs/teapot.stl");
            
            Mesh mshObject = mshSmall.mshCreateTransformed(new(6,6,6), Vector3.Zero);

            // ~~ Create the object ~~
            Fixture.Object oObject = new(mshObject,
                                        20,
                                        35,
                                        3,
                                        20);
            
            // ~~ Create the fixture ~~            
            Fixture oFixture = new(oBase, oObject, new ProgressReporter.Silent());
            
            
            // ~~ Export the Fixture as an STL file ~~
            oFixture.voxAsVoxels().mshAsMesh().SaveToStlFile(Path.Combine(  Utils.strDocumentsFolder(), 
                                                                            "Downloads/Coding4Engineers/STLs/Results/Fixture.stl"));
        }
    }
    
    public abstract class ProgressReporter
    {
        public abstract void AddObject( Voxels vox,
                                        int iGroupID = 0);

        public abstract void AddObject( Mesh msh, 
                                        int  iGroupID = 0);

        public abstract void SetGroupMaterial(  int iID,
                                                ColorFloat clr,
                                                float fMetallic,
                                                float fRoughness);

        public abstract void ReportTask(string strTask);
        
        public class Active : ProgressReporter
        {
            public override void AddObject(Voxels vox, int iGroupID = 0)
            {
                Library.oViewer().Add(vox, iGroupID);
            }

            public override void AddObject(Mesh msh, int iGroupID = 0)
            {
                Library.oViewer().Add(msh, iGroupID);
            }

            public override void SetGroupMaterial(  int iID,
                ColorFloat clr,
                float fMetallic,
                float fRoughness)
            {
                Library.oViewer().SetGroupMaterial( iID, 
                    clr,
                    fMetallic,
                    fRoughness);
            }
        
            public override void ReportTask(string strTask)
            {
                Library.Log(strTask);
            }
        }
        
        public class Silent : ProgressReporter
        {
            public override void AddObject( Voxels vox,
                int iGroupID = 0)
            {}
        
            public override void AddObject( Mesh msh,
                int iGroupID = 0)
            {}
        
            public override void SetGroupMaterial(  int iID, 
                ColorFloat clr,
                float fMetallic,
                float fRoughness)
            {}
        
            public override void ReportTask(string strTask)
            {
                Library.Log(strTask);
            }
        }
    }
    
    public class Fixture
    {
        // ~~ Creates the Baseplate for the fixture ~~
        public class BasePlate
        {
            public BasePlate(   Vector2 vecSizeMM,
                                float fHoleSpacingMM,
                                float fHoleDiameterMM)
            {
                m_vecSize = vecSizeMM;
                m_fHoleDiameter = fHoleDiameterMM;
                m_fHoleSpacing = fHoleSpacingMM;
            }

            public float HoleDiameter => m_fHoleDiameter;

            public float HoleSpacing => m_fHoleSpacing;
            
            public Vector2  vecSize => m_vecSize;

            public bool bDoesFit(Voxels voxFlange)
            {
                return true;
            }

            public Voxels voxCreateMountableFlange(in Voxels voxFlange)
            {

                Lattice latDrill = new();
                for (int x = 0; x < nCountX; x++)
                {
                    for (int y = 0; y < nCountY; y++)
                    {
                        latDrill.AddBeam();
                    }
                }
                
                return new(voxFlange);
            }

            float m_fHoleSpacing;
            float m_fHoleDiameter;
            Vector2 m_vecSize;
        }
        
        
        // ~~ Create some Util variables ~~
        public class Object
        {
            public Object(   Mesh msh,
                float fObjectBottomMM,
                float fSleeveMM,
                float fWallMM,
                float fFlangeMM)
            {
                if (fObjectBottomMM < 0f)
                    throw new Exception("fObjectBottomMM must be greater than or equal to 0.");

                BBox3 oObjectBounds = msh.oBoundingBox();
                Vector3 vecOffset = new Vector3(-oObjectBounds.vecCenter().X,
                    -oObjectBounds.vecCenter().Y,
                    -oObjectBounds.vecMin.Z + fObjectBottomMM);

                m_fObjectTop = -oObjectBounds.vecMax.Z + fObjectBottomMM;
            
                m_voxObject     = new Voxels(msh.mshCreateTransformed(Vector3.One, vecOffset));
                m_fObjectBottom = fObjectBottomMM;
                m_fSleeve       = fSleeveMM;
                m_fWall         = fWallMM;
                m_fFlange       = fFlangeMM;
            }
            
            public Voxels voxObject()
            {
                return m_voxObject;
            }

            public float fWallMM()
            {
                return m_fWall;
            }

            public float fSleeveMM()
            {
                return m_fSleeve;
            }

            public float fFlangeHeightMM()
            {
                return m_fObjectBottom;
            }

            public float fFlangeWidthMM()
            {
                return m_fFlange;
            }

            public float m_fObjectTopMM()
            {
                return m_fObjectTop;  
            } 

            readonly float       m_fObjectTop; // ~ Acho esses "Readonly" meio inutil ~
        
            readonly Voxels      m_voxObject;
            readonly float       m_fObjectBottom;
            readonly float       m_fSleeve;
            readonly float       m_fWall;
            readonly float       m_fFlange;
        }
        
        
        
        public Fixture( BasePlate oPlate,
                        Object oObject,
                        ProgressReporter oProgress)
        {
            
            // ~~ Fixture and Sleeve ~~
            
            oProgress.ReportTask("Creating a new Fixture");
            
            m_voxFixture = new(oObject.voxObject());
            
            oProgress.ReportTask("Creating the Sleeve");
            
            m_voxFixture.Offset(oObject.fWallMM());
            m_voxFixture.ProjectZSlice(oObject.fFlangeHeightMM() + oObject.fSleeveMM(), 0);
            
            
            BBox3 oFixtureBounds = m_voxFixture.mshAsMesh().oBoundingBox();
            oFixtureBounds.vecMin.Z = 0;
            oFixtureBounds.vecMax.Z = oObject.fFlangeHeightMM() + oObject.fSleeveMM();

            Mesh mshIntersect = Utils.mshCreateCube(oFixtureBounds);
            m_voxFixture.BoolIntersect(new Voxels(mshIntersect));

            
            
            
            // ~~ Flange ~~
            
            oProgress.ReportTask("Building the Flange");
            
            Voxels voxFlange = new(m_voxFixture);
            voxFlange.Offset(oObject.fFlangeWidthMM());
            
            BBox3 oFlangeBounds = voxFlange.mshAsMesh().oBoundingBox();
            oFlangeBounds.vecMin.Z = 0;
            oFlangeBounds.vecMax.Z = oObject.fFlangeHeightMM();

            Mesh mshIntersectFlange = Utils.mshCreateCube(oFlangeBounds);
            voxFlange.BoolIntersect(new Voxels(mshIntersectFlange));
            
            oProgress.ReportTask("Flange done");
            
            // ~~ Adding the BasePlate Holes ~~
            
            if (!oPlate.bDoesFit(voxFlange))
                throw new Exception("Flange doesn't fit onto the base plate");

            voxFlange = oPlate.voxCreateMountableFlange(voxFlange);
            
            oProgress.ReportTask("Base plate done");
            
            m_voxFixture.BoolAdd(voxFlange);
            m_voxFixture.BoolSubtract(oObject.voxObject());
            
            // ~~ Make sure the object fits inside the fixture ~~
            
            oProgress.ReportTask("Obstructing the object");
            
            Voxels voxObjectRemove = new(oObject.voxObject());
            BBox3 oObjectRemoveBounds = voxObjectRemove.mshAsMesh().oBoundingBox();
            voxObjectRemove.ProjectZSlice(oObjectRemoveBounds.vecMin.Z,  oObjectRemoveBounds.vecMax.Z);
            m_voxFixture.BoolSubtract(voxObjectRemove);
            
            oProgress.ReportTask("Obstructing done");
            
            oProgress.ReportTask("Fixture building done");
            
            // m_voxFixture.Smoothen(0.25f);    ~ Smooths the edges of the voxels ~
            
            // ~~ Viewer ~~
            
            oProgress.ReportTask("Sending to the Viewer");
            
            oProgress.SetGroupMaterial(0, "da9c6b", 0.3f, 0.7f); // ~Default~
            oProgress.SetGroupMaterial(2, "FA02D755", 0.3f, 0.7f);
            oProgress.SetGroupMaterial(1, "20202055", 0.5f, 0.5f);
            
            oProgress.AddObject(oObject.voxObject(), 1);
            oProgress.AddObject(m_voxFixture);
            
            
            
            oProgress.ReportTask("Everything done, stored result as a file -> " + Path.Combine(Utils.strDocumentsFolder(),
                "Downloads/Coding4Engineers/STLs/Results/fixtures.stl"));
        }

        public Voxels voxAsVoxels()
        {
            return m_voxFixture;
        }
        
        readonly Voxels m_voxFixture;
    }
}