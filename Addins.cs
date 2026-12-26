using System;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using SolidWorks.Interop.sldworks;
using SolidWorks.Interop.swpublished;
using SolidWorks.Interop.swconst;

[assembly: ComVisible(false)]
namespace DriveLab {
    [ComVisible(true), Guid("46432F74-5049-4B86-B3F3-195DC21FFC01"),ClassInterface(ClassInterfaceType.AutoDispatch)]
    public class SpurPair : ToolBase, ISwAddin {
        public SpurPair():base(0){}
        public void Generate(){Open();}
    }
    [ComVisible(true), Guid("46432F74-5049-4B86-B3F3-195DC21FFC02"),ClassInterface(ClassInterfaceType.AutoDispatch)]
    public class ShaftSizing : ToolBase, ISwAddin {
        public ShaftSizing():base(1){}
        public void Generate(){Open();}
    }
    [ComVisible(true), Guid("46432F74-5049-4B86-B3F3-195DC21FFC03"),ClassInterface(ClassInterfaceType.AutoDispatch)]
    public class CycloidalCam : ToolBase, ISwAddin {
        public CycloidalCam():base(2){}
        public void Generate(){Open();}
    }
    public abstract class ToolBase {
        ISldWorks app;
        ICommandManager manager;
        readonly int kind;
        protected ToolBase(int k){kind=k;}
        public bool ConnectToSW(object host,int cookie) {
            app=(ISldWorks)host;
            if(!app.SetAddinCallbackInfo2(0,this,cookie)) return false;
            manager=app.GetCommandManager(cookie);
            int err=0;
            string name="DriveLab "+Design.Names[kind];
            ICommandGroup group=manager.CreateCommandGroup2(73920+kind,name,name,name,-1,true,ref err);
            if(group==null) return false;
            if(group.AddCommandItem2("Design "+Design.Names[kind],-1,name,name,-1,"Generate","",1,(int)swCommandItemType_e.swMenuItem)<0) return false;
            group.HasToolbar=false;
            group.HasMenu=true;
            return group.Activate();
        }
        public bool DisconnectFromSW(){
            if(manager!=null) manager.RemoveCommandGroup2(73920+kind,true);
            manager=null; app=null; return true;
        }
        protected void Open(){
            using(Form window=new Form()){
                window.Text="DriveLab   /   "+Design.Names[kind];
                window.Font=new Font("Segoe UI",10);
                window.AutoScaleMode=AutoScaleMode.Dpi;
                window.ClientSize=new Size(810,590);
                window.FormBorderStyle=FormBorderStyle.FixedDialog;
                window.MaximizeBox=false;
                window.StartPosition=FormStartPosition.CenterScreen;
                window.BackColor=Color.FromArgb(242,246,250);
                string[] labels=Design.Labels[kind];
                TextBox[] inputs=new TextBox[labels.Length];
                TextBox report=new TextBox{ReadOnly=true,Multiline=true,ScrollBars=ScrollBars.Vertical,
                    BackColor=Color.FromArgb(20,41,61),ForeColor=Color.White,Font=new Font("Consolas",10),
                    Location=new Point(355,15),Size=new Size(438,506)};
                window.Controls.Add(report);
                Button build=new Button{Text=kind==0?"Create both parts":"Create part",Location=new Point(610,535),Size=new Size(182,40)};
                Button save=new Button{Text="Save calculation",Location=new Point(355,535),Size=new Size(180,40)};
                window.Controls.AddRange(new Control[]{build,save});
                Design current=null;
                Action refresh=delegate {
                    current=null;
                    try {
                        double[] x=new double[inputs.Length];
                        for(int i=0;i<x.Length;i++)
                            if(!double.TryParse(inputs[i].Text.Replace(',','.'),NumberStyles.Float,CultureInfo.InvariantCulture,out x[i]))
                                throw new ArgumentException("Enter a number for "+labels[i]);
                        current=new Design(kind,x);
                        report.Text=current.Report.ToString();
                    } catch(ArgumentException e){report.Text=e.Message;}
                    save.Enabled=build.Enabled=current!=null;
                };
                for(int i=0;i<labels.Length;i++){
                    window.Controls.Add(new Label{Text=labels[i],Location=new Point(16,23+46*i),Size=new Size(204,30)});
                    inputs[i]=new TextBox{Text=Design.Defaults[kind][i].ToString(CultureInfo.InvariantCulture),
                        Location=new Point(220,20+46*i),Width=115};
                    window.Controls.Add(inputs[i]);
                    inputs[i].TextChanged+=delegate{refresh();};
                }
                refresh();
                save.Click+=delegate{
                    using(SaveFileDialog dialog=new SaveFileDialog{Filter="Text report|*.txt",FileName=Design.Names[kind]+".txt"})
                        if(dialog.ShowDialog(window)==DialogResult.OK)
                            try{System.IO.File.WriteAllText(dialog.FileName,report.Text);}
                            catch(Exception e){MessageBox.Show(window,e.Message);}
                };
                build.Click+=delegate{
                    window.UseWaitCursor=true;
                    try {
                        foreach(Part p in current.Parts) Cad.Make(app,p);
                        window.Close();
                    } catch(Exception e){MessageBox.Show(window,e.Message+"\nInspect any new unsaved parts before retrying.");}
                    finally{window.UseWaitCursor=false;}
                };
                window.ShowDialog();
            }
        }
    }
}
