using System;
using System.Runtime.InteropServices;
using SolidWorks.Interop.sldworks;
using DriveLab;
class Tests {
    static int checks;
    static void Assert(bool ok,string name) { if(!ok) throw new Exception(name); checks++; }
    static void Near(double a,double b,double tol=1e-6) { Assert(Math.Abs(a-b)<tol,a+" vs "+b); }
    static Design Sample(int k) {return new Design(k,Design.Defaults[k]);}
    static void Reject(int k,int i,double value) {
        double[] x=(double[])Design.Defaults[k].Clone(); x[i]=value;
        try { new Design(k,x); } catch(ArgumentException) { checks++; return; }
        throw new Exception("Invalid input accepted");
    }
    [STAThread] static int Main(string[] args) {
        try {
            Design gear=Sample(0),shaft=Sample(1),cam=Sample(2);
            Near(gear.Values["Centers (mm)"],60); Near(gear.Values["Tangential load (N)"],1500);
            Near(gear.Values["Contact ratio"],1.63519,0.0001);
            Near(gear.Values["Wheel tip (mm)"],84);
            Near(shaft.Values["Diameter (mm)"],29);
            Assert(shaft.Values["Static factor"]>=2 && shaft.Values["Twist (deg)"]<=0.5 && shaft.Values["Deflection (mm)"]<=0.2,"shaft");
            Near(cam.Values["Peak speed (mm/s)"],360);
            double v,a,dummy;
            Near(Design.Motion(.25,2,10,out v,out a),2.5-5/Math.PI);
            Near(v,5); Near(a,5*Math.PI);
            double upper=Design.Motion(.25001,2,10,out dummy,out dummy);
            double lower=Design.Motion(.24999,2,10,out dummy,out dummy);
            Near((upper-lower)/.00004,v);
            Reject(0,1,17); Reject(0,2,30.5); Reject(0,5,39); Reject(1,3,double.NaN); Reject(2,2,190);
            for(int z=18;z<=120;z++){
                Part p=new Design(0,2,z,40,20,10,0,0,0,10,100).Parts[0];
                for(int i=0;i<p.Edge.Count;i++) {
                    Point2 q=p.Edge[i],r=p.Edge[(i+1)%p.Edge.Count];
                    Assert(q.X*r.Y-q.Y*r.X>=-1e-8,"reversed profile");
                }
            }
            Console.WriteLine("Passed "+checks+" checks");
            if(args.Length>0 && args[0]=="--cad"){
                ISldWorks sw=(ISldWorks)Activator.CreateInstance(Type.GetTypeFromProgID("SldWorks.Application"));
                sw.Visible=true;
                Console.WriteLine("SOLIDWORKS "+sw.RevisionNumber());
                foreach(Design d in new[]{shaft,cam,gear}) foreach(Part p in d.Parts){
                    Console.WriteLine("Creating "+p.Name);
                    ModelDoc2 doc=Cad.Make(sw,p);
                    Console.WriteLine("Verified "+doc.GetTitle());
                    sw.CloseDoc(doc.GetTitle());
                }
            }
            return 0;
        } catch(Exception e){Console.Error.WriteLine(e);return 1;}
    }
}
