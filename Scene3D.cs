using System;
using System.Collections.Generic;
using System.Drawing;
using System.Numerics;

namespace Render3D
{
    public class Scene3D
    {
        public Scene3D() { }

        /// <summary>
        /// Создание сцены и загрузка данных об объектах и материалах
        /// </summary>
        /// <param name="objFile">Файл .obj с объектами и ссылкой на файл материалов</param>
        public Scene3D(string objFile)
        {
            LoadScene(objFile);
        }

        /// <summary>
        /// Словарь объектов на сцене
        /// </summary>
        public Dictionary<string, Object3D> objects = new Dictionary<string, Object3D>();
        /// <summary>
        /// Словарь материалов сцены
        /// </summary>
        public Dictionary<string, Color> materials = new Dictionary<string, Color>();
        /// <summary>
        /// Словарь камер на сцене
        /// </summary>
        public Dictionary<string, Camera3D> cameras = new Dictionary<string, Camera3D>();

        /// <summary>
        /// Загрузка данных об объектах и материалах в сцену
        /// </summary>
        /// <param name="objFile">Файл .obj с объектами и ссылкой на файл материалов</param>
        /// <returns>Сообщение об ошибке. Если вернулась пустая строка - ошибок нет</returns>
        public string LoadScene(string objFile)
        {
            // Сообщение об ошибке
            string msg = "";

            var (newObjects, newMaterials) = ObjParser.LoadObjectsFromFile(objFile);

            List<string> failedObjects = new List<string>();
            foreach (var o in newObjects.Keys)
            {
                if (!objects.ContainsKey(o))
                    objects.Add(o, newObjects[o]);
                else
                {
                    string newName = o;

                    while (objects.ContainsKey(newName))
                    {
                        int dotInd = newName.IndexOf('.');
                        if (dotInd != -1)
                        {
                            string numPart = newName.Substring(dotInd + 1);
                            if (int.TryParse(numPart, out int num))
                            {
                                num++;
                                string numstr = num.ToString();
                                while (numstr.Length < 3)
                                    numstr = 0 + numstr;
                                newName = newName.Substring(0, dotInd + 1) + numstr;
                            }
                        }
                        else
                            newName += ".001";
                    }

                    objects.Add(newName, newObjects[o]);
                }
            }

            List<string> failedMaterials = new List<string>();
            foreach (var m in newMaterials.Keys)
            {
                if (!materials.ContainsKey(m))
                    materials.Add(m, newMaterials[m]);
                else
                    failedMaterials.Add(m);
            }

            if (failedObjects.Count > 0 || failedMaterials.Count > 0)
            {
                msg = "Данные объекты уже были загружены:\r\n";
                foreach (var item in failedObjects)
                    msg += item + "\r\n";
                foreach (var item in failedMaterials)
                    msg += item + "\r\n";
            }

            return msg;
        }

        /// <summary>
        /// Создает камеру на сцене
        /// </summary>
        /// <param name="name">Имя камеры</param>
        /// <param name="position">Позиция камеры</param>
        /// <param name="rotation">Кватернион камеры
        /// ВНИМАНИЕ!
        /// Ось OX связанной СК камеры сонаправлена с направлением взгляда камеры</param>
        /// <param name="fov">Поле зрения в радианах</param>
        /// <param name="aspectRatio">Соотношение сторон</param>
        /// <param name="nearPlane">Расстояние до ближней плоскости отсечения</param>
        /// <param name="farPlane">Расстояние до дальней плоскости отсечения</param>
        /// <returns>Сообщение об ошибке. Если вернулась пустая строка - ошибок нет</returns>
        public string CreateCamera(
            string name,
            Vector3 position,
            Quaternion rotation,
            int width = 1000,
            int height = 1000,
            float fov = (float)Math.PI / 3f,
            float nearPlane = 0.1f,
            float farPlane = 1000.0f)
        {
            string msg = "";

            if (!cameras.ContainsKey(name))
                cameras.Add(name, new Camera3D(position, rotation, width, height, fov, nearPlane, farPlane));
            else
                msg = $"Камера с именем {name} уже имеется!";

            return msg;
        }

        public (string, Bitmap) RenderCamera(string name)
        {
            string msg = "";
            Bitmap img = null;

            if (cameras.ContainsKey(name))
            {
                Camera3D cam = cameras[name];

                cam.ClearImage();

                foreach (var obj in objects.Values)
                {
                    foreach (var face in obj.faces)
                    {
                        // Проверка, что грань видно
                        Vector3 normalGsk = Vector3.TransformNormal(face.normal.direction, obj.ModelMatrix);
                        Vector3 centerGsk = Vector3.Transform(face.Center, obj.ModelMatrix);

                        // Грань видна, если нормаль смотрит в сторону камеры: dot < 0
                        if (Vector3.Dot(normalGsk, centerGsk - cam.Position) >= 0)
                            continue;

                        // Проекция с отсечением по пирамиде видимости
                        List<Vector3> polygonPoints = cam.ProjectFace(face.Vertices, obj.ModelMatrix);

                        // Грань целиком за камерой или не даёт полигона
                        if (polygonPoints.Count < 3)
                            continue;

                        Color faceColor;
                        if (materials.ContainsKey(face.faceColor))
                            faceColor = materials[face.faceColor];
                        else
                            faceColor = Color.FromArgb((int)(0.8 * 255), (int)(0.8 * 255), (int)(0.8 * 255));

                        cam.DrawFace(Functions3D.CalcFaceDrawArea(polygonPoints), faceColor);
                    }
                }

                img = cam.GetBitmap();
            }
            else
                msg = $"Не найдена камера {name}";

            return (msg, img);
        }
    }
}