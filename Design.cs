using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace DriveLab {
public struct Point2 {
    public double X,Y;
    public Point2(double r,double angle) { X=r*Math.Cos(angle); Y=r*Math.Sin(angle); }
}
public class Part {
    public string Name;
    public double Depth,Bore,Diameter;
    public List<Point2> Edge=new List<Point2>();
    public Part(string name,double depth,double bore) { Name=name; Depth=depth; Bore=bore; }
}
public class Design {
    const double Pi=Math.PI, Rad=Pi/180;
    public List<Part> Parts=new List<Part>();
    public StringBuilder Report=new StringBuilder();
    public Dictionary<string,double> Values=new Dictionary<string,double>();
    public static readonly string[] Names={"Spur Pair","Shaft Sizing","Cycloidal Cam"};
    public static readonly string[][] Labels={
        new[]{"Module (mm)","Pinion teeth","Wheel teeth","Pressure angle (deg)","Face width (mm)","Pinion bore (mm)","Wheel bore (mm)","Pair backlash (mm)","Input torque (N m)","Input speed (rpm)"},
        new[]{"Span (mm)","Midspan force (N)","Torque (N m)","Yield strength (MPa)","Design factor","Young modulus (GPa)","Shear modulus (GPa)","Deflection limit (mm)","Twist limit (deg)"},
        new[]{"Base radius (mm)","Lift (mm)","Rise (deg)","High dwell (deg)","Return (deg)","Speed (rpm)","Thickness (mm)","Bore (mm)"}
    };
    public static readonly double[][] Defaults={
        new double[]{2,20,40,20,15,10,16,0.08,30,1200},
        new double[]{400,1000,80,300,2,210,80,0.2,0.5},
        new double[]{30,12,120,60,120,300,10,12}
    };
    static void Check(bool ok,string reason) { if(!ok) throw new ArgumentException(reason); }
    void Show(string key,double value) {
        Values.Add(key,value);
        Report.AppendLine(key.PadRight(25)+value.ToString("0.#####",CultureInfo.InvariantCulture));
    }
    public Design(int kind,params double[] x) {
        Check(x.Length==Labels[kind].Length,"Wrong input count.");
        Report.AppendLine("DRIVELAB  /  "+Names[kind]+"\r\n");
        for(int i=0;i<x.Length;i++){
            bool zero=kind==0 && (i>=5 && i<=7) || kind==2 && (i==3 || i==7);
            Check(x[i]>=(zero ? 0 : 0.001) && x[i]<=1e7,"Check "+Labels[kind][i]+".");
            Show(Labels[kind][i],x[i]);
        }
        Report.AppendLine("\r\nRESULTS");
        if(kind==0) Pair(x); else if(kind==1) Shaft(x); else Cam(x);
        foreach(Part p in Parts) {
            Check(p.Depth>=0.1 && p.Depth<=5000 && p.Diameter<=5000 && (p.Bore==0 || p.Bore>=0.1),"Dimension outside CAD range.");
            for(int i=0;i<p.Edge.Count;i++) {
                Point2 a=p.Edge[i], b=p.Edge[(i+1)%p.Edge.Count];
                double dx=b.X-a.X,dy=b.Y-a.Y;
                Check(dx*dx+dy*dy>1e-6 && a.X*a.X+a.Y*a.Y<6250000,"Profile too small or large. Adjust dimensions.");
            }
        }
        Report.AppendLine("\r\nPreliminary design only. See README for limits.");
    }
    static double Inv(double a){return Math.Tan(a)-a;}
    double Gear(double m,int z,double a,double width,double bore,double lash,string name) {
        double r=m*z/2, rb=r*Math.Cos(a), ra=r+m, rf=r-1.25*m;
        Check(bore/2+m<rf,"Allow more material around the bore.");
        Part p=new Part(name,width,bore);
        Parts.Add(p);
        Show(name+" pitch (mm)",2*r); Show(name+" base (mm)",2*rb);
        Show(name+" tip (mm)",2*ra); Show(name+" root (mm)",2*rf);
        double h=Pi/(2*z)-lash/(4*r)+Inv(a), step=2*Pi/z;
        double start=Math.Max(rb,rf), endAngle=Math.Acos(rb/ra);
        double low=h-Inv(Math.Acos(rb/start)), high=h-Inv(endAngle);
        Check(high>0 && low<step/2,"Tooth thickness or root gap invalid.");
        for(int k=0;k<z;k++) {
            double c=k*step;
            if(start-rf>0.002) p.Edge.Add(new Point2(rf,c-low));
            for(int side=-1;side<=1;side+=2) {
                for(int j=0;j<=12;j++){
                    double radius=start+(ra-start)*(side<0 ? j : 12-j)/12;
                    double angle=h-Inv(Math.Acos(Math.Min(1,rb/radius)));
                    p.Edge.Add(new Point2(radius,c+side*angle));
                }
                if(side<0) for(int j=1;j<4;j++) p.Edge.Add(new Point2(ra,c-high+j*high/2));
            }
            if(start-rf>0.002) p.Edge.Add(new Point2(rf,c+low));
            for(int j=1;j<4;j++) p.Edge.Add(new Point2(rf,c+low+j*(step-2*low)/4));
        }
        return Math.Sqrt(ra*ra-rb*rb)-r*Math.Sin(a);
    }
    void Pair(double[] x) {
        double m=x[0],a=x[3]*Rad, ratio=x[2]/x[1];
        Check(m>=0.5 && m<=20 && x[3]>=15 && x[3]<=25 && x[7]<=0.2*m,"Use module 0.5 to 20, angle 15 to 25 and backlash <= 0.2 module.");
        int min=(int)Math.Ceiling(2/Math.Pow(Math.Sin(a),2));
        for(int i=1;i<=2;i++) Check(x[i]==(int)x[i] && x[i]>=min && x[i]<=120,"Use integer teeth "+min+" to 120 to avoid undercut.");
        double path=Gear(m,(int)x[1],a,x[4],x[5],x[7],"Pinion")+Gear(m,(int)x[2],a,x[4],x[6],x[7],"Wheel");
        double ft=2000*x[8]/(m*x[1]);
        Show("Ratio",ratio); Show("Centers (mm)",m*(x[1]+x[2])/2);
        Show("Contact ratio",path/(Pi*m*Math.Cos(a)));
        Show("Tangential load (N)",ft); Show("Radial load (N)",ft*Math.Tan(a));
        Show("Output speed (rpm)",x[9]/ratio); Show("Ideal torque (N m)",x[8]*ratio);
        Show("Power (kW)",x[8]*x[9]*Pi/30000);
        Report.AppendLine("Sampled flanks, simplified roots. Separate parts.");
    }
    void Shaft(double[] x) {
        double l=x[0], f=x[1], t=x[2]*1000, moment=f*l/4;
        Check(x[4]>=1,"Design factor must be at least one.");
        double stressTerm=16*Math.Sqrt(4*moment*moment+3*t*t)/Pi;
        double flex=4*f*l*l*l/(3*Pi*x[5]*1000), twist=32*t*l/(Pi*x[6]*1000);
        double ds=Math.Pow(stressTerm*x[4]/x[3],1.0/3);
        double df=Math.Pow(flex/x[7],0.25), dt=Math.Pow(twist/(Rad*x[8]),0.25);
        double d=Math.Ceiling(Math.Max(ds,Math.Max(df,dt)));
        Show("Strength min (mm)",ds); Show("Deflection min (mm)",df); Show("Twist min (mm)",dt);
        Show("Diameter (mm)",d); Show("Von Mises (MPa)",stressTerm/Math.Pow(d,3));
        Show("Static factor",x[3]*Math.Pow(d,3)/stressTerm);
        Show("Deflection (mm)",flex/Math.Pow(d,4)); Show("Twist (deg)",twist/Math.Pow(d,4)/Rad);
        Parts.Add(new Part("Shaft",l,0){Diameter=d});
        Report.AppendLine("Simply supported, uniform solid shaft. Static loads.");
    }
    public static double Motion(double u,double beta,double lift,out double v,out double acc) {
        v=lift*(1-Math.Cos(2*Pi*u))/beta;
        acc=2*Pi*lift*Math.Sin(2*Pi*u)/(beta*beta);
        return lift*(u-Math.Sin(2*Pi*u)/(2*Pi));
    }
    void Cam(double[] x) {
        double r=x[0], h=x[1], rise=x[2], back=x[4], start=rise+x[3], w=x[5]*Pi/30;
        Check(r>=2 && x[7]/2+1<r && rise>=10 && back>=10 && start+back<=360,"Check bore, base and angles. Rise and return each need 10 degrees minimum and total cycle <= 360.");
        Part p=new Part("Cam",x[6],x[7]); Parts.Add(p);
        double maxAngle=0;
        for(int i=0;i<3600;i++) {
            double theta=i/10.0, s=0,v=0,acc=0;
            if(theta<rise) s=Motion(theta/rise,rise*Rad,h,out v,out acc);
            else if(theta<start) s=h;
            else if(theta<start+back) s=h+Motion((theta-start)/back,back*Rad,-h,out v,out acc);
            maxAngle=Math.Max(maxAngle,Math.Atan(Math.Abs(v)/(r+s))/Rad);
            if(i%10==0) p.Edge.Add(new Point2(r+s,theta*Rad));
        }
        double b=Math.Min(rise,back)*Rad;
        Show("Low dwell (deg)",360-start-back);
        Show("Peak speed (mm/s)",2*h*w/b); Show("Peak accel (m/s^2)",2*Pi*h*w*w/(b*b*1000));
        Show("Peak pressure (deg)",maxAngle);
        Report.AppendLine("Radial knife-edge follower. Clockwise cam rotation.");
    }
}
}
