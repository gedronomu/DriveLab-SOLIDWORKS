using System;
using System.IO;
using SolidWorks.Interop.sldworks;
using SolidWorks.Interop.swconst;

namespace DriveLab {
public static class Cad {
    public static ModelDoc2 Make(ISldWorks app,Part p) {
        string template=app.GetUserPreferenceStringValue((int)swUserPreferenceStringValue_e.swDefaultTemplatePart);
        if(!File.Exists(template)) throw new Exception("Set a default part template in SOLIDWORKS options.");
        ModelDoc2 doc=(ModelDoc2)app.NewDocument(template,0,0,0);
        if(doc==null) throw new Exception("Cannot create new part.");
        Feature plane=(Feature)doc.FirstFeature();
        while(plane!=null && plane.GetTypeName2()!="RefPlane") plane=(Feature)plane.GetNextFeature();
        if(plane==null || !plane.Select2(false,0)) throw new Exception("Missing reference plane.");
        SketchManager sm=doc.SketchManager;
        sm.InsertSketch(true);
        Sketch sketch=sm.ActiveSketch;
        if(sketch==null) throw new Exception("Sketch unavailable.");
        bool old=sm.AddToDB, display=sm.DisplayWhenAdded;
        try {
            sm.AddToDB=true; sm.DisplayWhenAdded=false;
            if(p.Diameter>0 && sm.CreateCircleByRadius(0,0,0,p.Diameter/2000)==null) throw new Exception("Circle failed.");
            for(int i=0;i<p.Edge.Count;i++) {
                Point2 a=p.Edge[i], b=p.Edge[(i+1)%p.Edge.Count];
                if(sm.CreateLine(a.X/1000,a.Y/1000,0,b.X/1000,b.Y/1000,0)==null)
                    throw new Exception("Segment failed at "+i);
            }
            if(p.Bore>0 && sm.CreateCircleByRadius(0,0,0,p.Bore/2000)==null) throw new Exception("Bore failed.");
        } finally {
            sm.DisplayWhenAdded=display; sm.AddToDB=old;
            sm.InsertSketch(true);
        }
        doc.ClearSelection2(true);
        if(!((Feature)sketch).Select2(false,0)) throw new Exception("Cannot select profile.");
        Feature boss=doc.FeatureManager.FeatureExtrusion2(true,false,false,0,0,p.Depth/1000,0,false,false,false,false,0,0,false,false,false,false,true,true,true,0,0,false);
        if(boss==null || !doc.EditRebuild3() || ((object[])((PartDoc)doc).GetBodies2((int)swBodyType_e.swSolidBody,false) ?? new object[0]).Length!=1)
            throw new Exception("Check the generated sketch. Expected one solid.");
        boss.Name="DriveLab "+p.Name;
        doc.ViewZoomtofit2();
        return doc;
    }
}
}

