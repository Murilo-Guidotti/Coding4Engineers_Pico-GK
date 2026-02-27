using System.Numerics;
using PicoGK;

namespace Coding4Engineers.fixture
{
    public static class FixtureMakerApp
    {
        public static void Run()
        {
            Fixture.BasePlate       oBase = new(new (300,200),20,3);

            // ~~ Import the STL from a File in the location X ~~
            Mesh mshSmall = Mesh.mshFromStlFile("../../../STLs/teapot.stl");
            
            Mesh mshObject = mshSmall.mshCreateTransformed(new(6,6,6), Vector3.Zero);

            // ~~ Create the object ~~
            Fixture.Object oObject = new(       mshObject,
                                        10,
                                            22, 
                                            8,
                                            25);
            
            // ~~ Create the fixture ~~            
            Fixture oFixture = new(oBase, oObject, new ProgressReporter.Active());
            
            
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
                                float fHoleRadiusMM)
            {
                m_vecSize = vecSizeMM;
                m_fHoleRadius = fHoleRadiusMM;
                m_fHoleSpacing = fHoleSpacingMM;
            }

            public float HoleRadius() => m_fHoleRadius;

            public float HoleSpacing() => m_fHoleSpacing;
            
            public Vector2  vecSize() => m_vecSize;

            public bool bDoesFit(in Voxels voxFlange)
            {
                BBox3 oBox = voxFlange.mshAsMesh().oBoundingBox();
                
                
                if (oBox.vecSize().X > m_vecSize.X)
                    return false;
                
                if (oBox.vecSize().Y > m_vecSize.Y)
                    return false;
                
                return true;
            }

            public Voxels voxCreateMountableFlange(in Voxels voxFlange)
            {
                if (!bDoesFit(voxFlange))
                    throw new Exception("Flange doesn't fit onto the base plate");


                BBox3 oBox = voxFlange.mshAsMesh().oBoundingBox();
                
                int nXCount = (int)  float.Ceiling(oBox.vecSize().X / m_fHoleSpacing) + 1; 
                int nYCount = (int)  float.Ceiling(oBox.vecSize().Y / m_fHoleSpacing) + 1;

                Vector3 vecOrigin = oBox.vecCenter() - new Vector3(     m_fHoleSpacing * (nXCount / 2),
                                                                        m_fHoleSpacing * (nYCount /2),
                                                                        0);

                Vector3 vecBegin    = vecOrigin;
                Vector3 vecEnd      = vecOrigin;

                vecBegin.Z  = oBox.vecMax.Z + 1;
                vecEnd.Z    = oBox.vecMin.Z - 1;
                
                Lattice latDrill = new();
                
                for (int x = 0; x < nXCount; x++)
                {
                    vecBegin.Y  = vecOrigin.Y;
                    vecEnd.Y    = vecOrigin.Y;
                    
                    for (int y = 0; y < nYCount; y++)
                    {
                        latDrill.AddBeam(vecBegin, vecEnd, m_fHoleRadius, m_fHoleRadius);

                        vecBegin.Y  += m_fHoleSpacing;
                        vecEnd.Y    += m_fHoleSpacing;
                    }

                    vecBegin.X  += m_fHoleSpacing;
                    vecEnd.X    += m_fHoleSpacing;
                }

                
                Voxels  voxDrilledFlange = voxFlange - new Voxels(latDrill); // ~~ Subtract ~~
                
                return voxDrilledFlange;
            }

            float m_fHoleSpacing;
            float m_fHoleRadius;
            Vector2 m_vecSize;
        }
        
        
        // ~~ Create some Util variables ~~
        public class Object
        {
            public Object(   Mesh msh,
                float fObjectBottomMM,
                float fSleeveMM,
                float fWallMM,
                float fFlangeMM,
                float fObjectTolerance = 0.1f)
            {
                if (fObjectBottomMM < 0f)
                    throw new Exception("fObjectBottomMM must be greater than 0.");
                
                if(fObjectTolerance < 0f)
                    throw new Exception("fObjectTolerance must be greater than 0.");

                BBox3 oObjectBounds = msh.oBoundingBox();
                Vector3 vecOffset = new Vector3(-oObjectBounds.vecCenter().X,
                    -oObjectBounds.vecCenter().Y,
                    -oObjectBounds.vecMin.Z + fObjectBottomMM);
            
                m_voxObject         = new Voxels(msh.mshCreateTransformed(Vector3.One, vecOffset));
                m_fObjectBottom     = fObjectBottomMM;
                m_fSleeve           = fSleeveMM;
                m_fWall             = fWallMM;
                m_fFlange           = fFlangeMM;
                m_fObjectTolerance  = fObjectTolerance;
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

            public float FObjectTolerance()
            {
                return m_fObjectTolerance;
            }

            // ~ Acho esses "Readonly" meio inutil ~
        
            readonly Voxels      m_voxObject;
            readonly float       m_fObjectBottom;
            readonly float       m_fSleeve;
            readonly float       m_fWall;
            readonly float       m_fFlange;
            readonly float       m_fObjectTolerance;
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
            
            voxFlange &= new Voxels(Utils.mshCreateCube(oFlangeBounds)); // ~~ Intersect ~~
            
            oProgress.ReportTask("Flange done");
            
            // ~~ Adding the BasePlate Holes ~~
            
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
            oProgress.SetGroupMaterial(1, "10101050", 0.5f, 0.5f);
            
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