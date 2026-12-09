using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Numerics;
using System.Diagnostics;
using Render3D;

namespace Render3DTest
{
    public partial class Form1 : Form
    {
        public Form1()
        {
            InitializeComponent();

            timer1.Interval = (int)(1.0 / 60 * 1000);

            Point pbCenter = new Point(pictureBox1.Width / 2, pictureBox1.Height / 2);

            Cursor.Position = pictureBox1.PointToScreen(pbCenter);

            scene = new Scene3D();
            //scene.LoadScene("C:\\Users\\user\\Desktop\\Dima\\Тесты\\Render3DTest\\Render3DTest\\Models\\Plane.obj");
            
            /*
             */
            for (int i = 0; i < 1000; i++)
                scene.LoadScene("C:\\Users\\user\\Desktop\\Dima\\Тесты\\Render3DTest\\Render3DTest\\Models\\TwoCubes.obj");
            randomx = new Random(rnd.Next());
            randomy = new Random(rnd.Next());
            randomz = new Random(rnd.Next());

            foreach (var item in scene.objects.Values)
            {
                Vector3 newCords = new Vector3(
                    (float)(randomx.NextDouble() * 100) - 50,
                    (float)(randomy.NextDouble() * 100) - 50,
                    (float)(randomz.NextDouble() * 100) - 50
                    );

                Quaternion newQ = 
                    Quaternion.CreateFromAxisAngle(Vector3.UnitX, (float)(randomx.NextDouble() * 1) - 0.5f) *
                    Quaternion.CreateFromAxisAngle(Vector3.UnitZ, (float)(randomy.NextDouble() * 1) - 0.5f) *
                    Quaternion.CreateFromAxisAngle(Vector3.UnitY, (float)(randomz.NextDouble() * 1) - 0.5f);

                item.MoveObject(newCords, newQ);
            }

            //scene.CreateCamera("cam1", new Vector3(0, 0, -10), Quaternion.CreateFromAxisAngle(Vector3.UnitY, -90 / 57.3f), pictureBox1.Width, pictureBox1.Height);
            scene.CreateCamera("cam1", new Vector3(0, 0, -150), Quaternion.CreateFromAxisAngle(Vector3.UnitY, -90 / 57.3f), pictureBox1.Width, pictureBox1.Height);

            mainCam = scene.cameras["cam1"];

            MouseWheel += Form1_MouseWheel;
        }

        Random rnd = new Random();

        Random randomx;
        Random randomy;
        Random randomz;

        Scene3D scene;
        Camera3D mainCam;

        Stopwatch stopwatch = new Stopwatch();

        private void Render()
        {
            stopwatch.Restart();

            var (msg, img) = scene.RenderCamera("cam1");

            if (msg == "")
                pictureBox1.Image = img;
            else
                MessageBox.Show(msg);

            stopwatch.Stop();

            long frameTime = stopwatch.ElapsedMilliseconds;

            Text = $"X: {mainCam.Position.X} Y: {mainCam.Position.Y} Z: {mainCam.Position.Z} FOV: {mainCam.Fov * 57.3f} frameTime: {frameTime} ms";
        }

        bool pause = false;

        float speed = 3.0f;

        private void Form1_KeyDown(object sender, KeyEventArgs e)
        {
            switch (e.KeyCode)
            {
                case Keys.W:
                    if (!pause)
                        mainCam.MoveCamera(mainCam.Position + Vector3.Transform(Vector3.UnitX, mainCam.Rotation) * speed, mainCam.Rotation);
                    break;

                case Keys.S:
                    if (!pause)
                        mainCam.MoveCamera(mainCam.Position - Vector3.Transform(Vector3.UnitX, mainCam.Rotation) * speed, mainCam.Rotation);
                    break;

                case Keys.D:
                    if (!pause)
                        mainCam.MoveCamera(mainCam.Position + Vector3.Transform(Vector3.UnitZ, mainCam.Rotation) * speed, mainCam.Rotation);
                    break;

                case Keys.A:
                    if (!pause)
                        mainCam.MoveCamera(mainCam.Position - Vector3.Transform(Vector3.UnitZ, mainCam.Rotation) * speed, mainCam.Rotation);
                    break;

                case Keys.X:
                    if (!pause)
                        mainCam.MoveCamera(mainCam.Position + Vector3.Transform(Vector3.UnitY, mainCam.Rotation) * speed, mainCam.Rotation);
                    break;

                case Keys.Z:
                    if (!pause)
                        mainCam.MoveCamera(mainCam.Position - Vector3.Transform(Vector3.UnitY, mainCam.Rotation) * speed, mainCam.Rotation);
                    break;

                case Keys.E:
                    if (!pause)
                        mainCam.MoveCamera(mainCam.Position, mainCam.Rotation * Quaternion.CreateFromAxisAngle(Vector3.UnitX, 1 / 57.3f));
                    break;

                case Keys.Q:
                    if (!pause)
                        mainCam.MoveCamera(mainCam.Position, mainCam.Rotation * Quaternion.CreateFromAxisAngle(Vector3.UnitX, -1 / 57.3f));
                    break;

                case Keys.Escape:
                    pause = !pause;
                    break;

                default:
                    break;
            }
        }

        float sensitivity = 0.2f;
        bool init = false;
        private void pictureBox1_MouseMove(object sender, MouseEventArgs e)
        {
            if (pause)
                return;

            Point pbCenter = new Point(pictureBox1.Width / 2, pictureBox1.Height / 2);

            if (!init)
            {
                init = true;
                Cursor.Position = pictureBox1.PointToScreen(pbCenter);
                return;
            }

            Point delta = new Point(e.Location.X - pbCenter.X, e.Location.Y - pbCenter.Y);
            Cursor.Position = pictureBox1.PointToScreen(pbCenter);

            if (delta.X == 0 && delta.Y == 0)
                return;

            mainCam.MoveCamera(mainCam.Position, mainCam.Rotation *
                Quaternion.CreateFromAxisAngle(Vector3.UnitY, -delta.X * sensitivity / 57.3f) *
                Quaternion.CreateFromAxisAngle(Vector3.UnitZ, -delta.Y * sensitivity / 57.3f)
                );
        }

        private void Form1_MouseWheel(object sender, MouseEventArgs e)
        {
            if (pause)
                return;

            mainCam.SetProjectionParams(mainCam.Fov + e.Delta * 0.0001f, mainCam.Width, mainCam.Height, mainCam.NearPlane, mainCam.FarPlane);
        }

        private void pictureBox1_Resize(object sender, EventArgs e)
        {
            mainCam.SetProjectionParams(mainCam.Fov, pictureBox1.Width, pictureBox1.Height, mainCam.NearPlane, mainCam.FarPlane);
        }

        float time = 0;

        private void timer1_Tick(object sender, EventArgs e)
        {
            //var obj = scene.objects[scene.objects.Keys.First()];
            //
            //obj.MoveObject(obj.Position, obj.Rotation * Quaternion.CreateFromAxisAngle(Vector3.UnitY, 1/57.3f));
            //
            //var obj1 = scene.objects["Cube.001"];
            //
            //obj1.MoveObject(new Vector3(0, 0, -5) + Vector3.UnitY * 2.0f * (float)Math.Sin(10 * time * time), obj1.Rotation);
            //
            //time += timer1.Interval / 1000.0f;
            /*
             */
            foreach (var item in scene.objects.Values)
            {
                Vector3 newCords = item.Position + new Vector3(
                    (float)(randomx.NextDouble() * 1) - 0.5f,
                    (float)(randomy.NextDouble() * 1) - 0.5f,
                    (float)(randomz.NextDouble() * 1) - 0.5f
                    );

                Quaternion newQ = item.Rotation *
                    Quaternion.CreateFromAxisAngle(Vector3.UnitX, (float)(randomx.NextDouble() * 0.2) - 0.1f) *
                    Quaternion.CreateFromAxisAngle(Vector3.UnitZ, (float)(randomy.NextDouble() * 0.2) - 0.1f) *
                    Quaternion.CreateFromAxisAngle(Vector3.UnitY, (float)(randomz.NextDouble() * 0.2) - 0.1f);

                item.MoveObject(newCords, newQ);
            }
            Render();
        }
    }
}
