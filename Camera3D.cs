using System.Collections.Generic;
using System.Drawing;
using System.Numerics;
using System;
using System.Drawing.Imaging;
using static Render3D.Functions3D;
using System.Runtime.InteropServices;

namespace Render3D
{
    /// <summary>
    /// Класс камеры
    /// </summary>
    public class Camera3D
    {
        public Camera3D() { }

        /// <summary>
        /// Создает объект камеры для рендера
        /// </summary>
        /// <param name="position">Позиция камеры</param>
        /// <param name="rotation">Кватернион камеры
        /// ВНИМАНИЕ!
        /// Ось OX связанной СК камеры сонаправлена с направлением взгляда камеры</param>
        /// <param name="fov">Поле зрения в радианах</param>
        /// <param name="aspectRatio">Соотношение сторон</param>
        /// <param name="nearPlane">Расстояние до ближней плоскости отсечения</param>
        /// <param name="farPlane">Расстояние до дальней плоскости отсечения</param>
        public Camera3D(
            Vector3 position,
            Quaternion rotation,
            int width = 1000,
            int height = 1000,
            float fov = (float)Math.PI / 3f,
            float nearPlane = 0.1f,
            float farPlane = 1000.0f
            )
        {
            this.position = position;
            this.rotation = rotation;
            CalcCameraModelMatrix();

            SetProjectionParams(fov, width, height, nearPlane, farPlane);
        }

        #region ------------------Изображение------------------
        /// <summary>
        /// Массив цветов в пикселях изображения.
        /// Каждая переменная - 4 byte данных в формате ARGB
        /// </summary>
        public Int32[] colorData;
        /// <summary>
        /// Массив дальностей пикселей
        /// </summary>
        public float[] depthData;

        public void DrawFace(FaceDrawArea area, Color faceColor)
        {
            for (int y = Math.Max(area.yMin, 0);
                y <= Math.Min(area.yMax, height - 1); y++)
            {
                List<Vector3> pts = area.rows[y - area.yMin];

                if (pts == null || pts.Count < 2) continue;

                int rowBase = y * width;
                for (int i = 0; i + 1 < pts.Count; i += 2)
                {
                    Vector3 pt1 = pts[i];
                    Vector3 pt2 = pts[i + 1];

                    // Тот же центр-пикселя: колонка x покрыта, если xL <= x + 0.5 < xR
                    int xFrom = (int)Math.Ceiling(pt1.X - 0.5f);
                    int xTo = (int)Math.Ceiling(pt2.X - 0.5f) - 1;

                    // Отсечение по вьюпорту
                    if (xFrom < 0) xFrom = 0;
                    if (xTo > width - 1) xTo = width - 1;
                    if (xTo < xFrom) continue;

                    // Подготовка к попиксельной зарисовке
                    float dx = pt2.X - pt1.X;
                    float zStep = dx == 0f ? 0f : (pt2.Z - pt1.Z) / dx;
                    float z = pt1.Z + zStep * (xFrom + 0.5f - pt1.X);
                    int pixelPos = rowBase + xFrom;

                    // Запись побитовых данных о цвете с учетом дальности
                    for (int x = xFrom; x <= xTo; x++)
                    {
                        // Если предыдущий пиксель получен с большей дальности,
                        // то его можно перезаписать
                        if (depthData[pixelPos] < z)
                        {
                            depthData[pixelPos] = z;
                            colorData[pixelPos] = faceColor.ToArgb();
                        }
                        pixelPos++;
                        z += zStep;
                    }
                }
            }
        }

        public Bitmap GetBitmap()
        {
            Bitmap bitmap = new Bitmap(width, height, PixelFormat.Format32bppArgb);

            BitmapData bmpData = bitmap.LockBits(
                new Rectangle(0, 0, width, height),
                ImageLockMode.WriteOnly,
                PixelFormat.Format32bppArgb);

            Marshal.Copy(colorData, 0, bmpData.Scan0, width * height);
            bitmap.UnlockBits(bmpData);

            return bitmap;
        }

        public void ClearImage()
        {
            int pixelCount = width * height;

            if (colorData == null ||
                depthData == null ||
                colorData.Length != pixelCount ||
                depthData.Length != pixelCount)
            {
                colorData = new Int32[pixelCount];
                depthData = new float[pixelCount];
            }
            else
            {
                Array.Clear(colorData, 0, pixelCount - 1);
                Array.Clear(depthData, 0, pixelCount - 1);
            }
        }

        #endregion

        #region ------------------Положение и поворот камеры------------------
        private Vector3 position = Vector3.Zero;
        private Quaternion rotation = Quaternion.Identity;
        /// <summary>
        /// Позиция камеры
        /// </summary>
        public Vector3 Position { get { return position; } }
        /// <summary>
        /// Кватернион камеры
        /// ВНИМАНИЕ!
        /// Ось OX связанной СК камеры сонаправлена с направлением взгляда камеры
        /// </summary>
        public Quaternion Rotation { get { return rotation; } }

        /// <summary>
        /// Изменение положение и поворота камеры
        /// </summary>
        /// <param name="position">Позиция камеры</param>
        /// <param name="rotation">Кватернион камеры</param>
        public void MoveCamera(Vector3 position, Quaternion rotation)
        {
            this.position = position;
            this.rotation = rotation;

            CalcCameraModelMatrix();
            CalcCameraMatrix();
        }
        #endregion

        #region ------------------Параметры проекции------------------
        private float fov = (float)Math.PI / 3f; // 60 градусов
        private float aspectRatio = 1;
        private float nearPlane = 0.1f;
        private float farPlane = 1000.0f;
        private int width = 1000;
        private int height = 1000;
        /// <summary>
        /// Поле зрения в радианах
        /// </summary>
        public float Fov
        {
            get { return fov; }
            set
            {
                if (value < 1 / 57.3f)
                    fov = 1 / 57.3f;
                else if (value > 180 / 57.3f)
                    fov = 180 / 57.3f;
                else
                    fov = value;
            }
        }
        /// <summary>
        /// Соотношение сторон
        /// </summary>
        public float AspectRatio { get { return aspectRatio; } }
        /// <summary>
        /// Расстояние до ближней плоскости отсечения
        /// </summary>
        public float NearPlane { get { return nearPlane; } }
        /// <summary>
        /// Расстояние до дальней плоскости отсечения
        /// </summary>
        public float FarPlane { get { return farPlane; } }
        /// <summary>
        /// Ширина вьюпорта в пикселях
        /// </summary>
        public int Width { get { return width; } }
        /// <summary>
        /// Высота вьюпорта в пикселях
        /// </summary>
        public int Height { get { return height; } }

        public void SetProjectionParams(float fov, int width, int height, float nearPlane, float farPlane)
        {
            Fov = fov;
            this.width = width;
            this.height = height;
            aspectRatio = (float)width / height;
            this.nearPlane = nearPlane;
            this.farPlane = farPlane;
            ClearImage();
            CalcCameraMatrix();
        }
        #endregion

        #region ------------------Преобразование координат------------------
        /// <summary>
        /// Матрица перехода из глобальной СК в ССК камеры
        /// </summary>
        Matrix4x4 cameraModelMatrix = Matrix4x4.Identity;
        /// <summary>
        /// Создает матрицу перехода из глобальной СК в ССК камеры
        /// </summary>
        private void CalcCameraModelMatrix()
        {
            cameraModelMatrix = CreateModelMatrix(
                position,
                rotation,
                Vector3.One);
        }
        /// <summary>
        /// Создает матрицу перехода из глобальной СК в СК, связанную с камерой
        /// Центр данной СК расположен в центре камеры
        /// Ось OX направлена по направлению взгляда камеры
        /// Ocь OY направлена к верху камеры
        /// Ось OZ дополняет СК до правой
        /// </summary>
        public Matrix4x4 CreateViewMatrixLookAt()
        {
            // Получаем базовые векторы камеры
            Vector3 cameraForward = Vector3.TransformNormal(Vector3.UnitX, cameraModelMatrix);
            Vector3 cameraUp = Vector3.TransformNormal(Vector3.UnitY, cameraModelMatrix);

            // Точка, куда смотрит камера
            Vector3 target = position + cameraForward;

            // Создаем матрицу перехода из глобальной СК в СК, связанную с камерой
            return Matrix4x4.CreateLookAt(
                position,
                target,
                cameraUp);
        }

        /// <summary>
        /// Матрица преобразования из глобальных координат в проекцию на камеру
        /// </summary>
        public Matrix4x4 cameraMatrix = Matrix4x4.Identity;

        private void CalcCameraMatrix()
        {
            // Создаем матрицы преобразования камеры
            Matrix4x4 viewMatrix = CreateViewMatrixLookAt();
            Matrix4x4 projectionMatrix = Matrix4x4.CreatePerspectiveFieldOfView(
                fov, aspectRatio, nearPlane, farPlane);

            // Полная матрица преобразования камеры
            cameraMatrix = viewMatrix * projectionMatrix;
        }

        /// <summary>
        /// Отсекает полигон в клип-пространстве по одной плоскости.
        /// dist возвращает расстояние со знаком: >= 0 — внутри, < 0 — снаружи.
        /// </summary>
        private static List<Vector4> ClipPlane(List<Vector4> poly, Func<Vector4, float> dist)
        {
            if (poly.Count == 0)
                return poly;

            List<Vector4> res = new List<Vector4>(poly.Count + 1);

            for (int i = 0; i < poly.Count; i++)
            {
                Vector4 cur = poly[i];
                Vector4 next = poly[(i + 1) % poly.Count];

                float dCur = dist(cur);
                float dNext = dist(next);

                bool curIn = dCur >= 0;
                bool nextIn = dNext >= 0;

                // Вершину внутри оставляем всегда
                if (curIn)
                    res.Add(cur);

                // Ребро пересекает плоскость — добавляем точку разреза
                if (curIn != nextIn)
                {
                    float t = dCur / (dCur - dNext);
                    res.Add(Vector4.Lerp(cur, next, t));
                }
            }

            return res;
        }

        /// <summary>
        /// Проецирует полигон с отсечением по пирамиде видимости.
        /// Возвращает экранные точки; в .Z хранится W из клип-пространства
        /// (пригодится для z-буфера). Если грань целиком за камерой — пустой список.
        /// </summary>
        public List<Vector3> ProjectFace(List<Vertice> points, Matrix4x4 objMatrix)
        {
            // 1. Переводим вершины в клип-пространство
            List<Vector4> poly = new List<Vector4>(points.Count);
            Matrix4x4 fullMatrix = objMatrix * cameraMatrix;
            foreach (var pt in points)
                poly.Add(Vector4.Transform(new Vector4(pt.position, 1f), fullMatrix));

            // 2. Отсекаем по шести плоскостям пирамиды видимости
            poly = ClipPlane(poly, v => v.Z);        // ближняя:  NDC.Z >= 0
            poly = ClipPlane(poly, v => v.W - v.Z);  // дальняя:  NDC.Z <= 1
            poly = ClipPlane(poly, v => v.X + v.W);  // левая:    NDC.X >= -1
            poly = ClipPlane(poly, v => v.W - v.X);  // правая:   NDC.X <= 1
            poly = ClipPlane(poly, v => v.Y + v.W);  // нижняя:   NDC.Y >= -1
            poly = ClipPlane(poly, v => v.W - v.Y);  // верхняя:  NDC.Y <= 1

            // 3. Перспективное деление и перевод на экран
            List<Vector3> res = new List<Vector3>(poly.Count);
            foreach (var c in poly)
            {
                if (c.W <= float.Epsilon) // страховка, после отсечения W всегда > 0
                    continue;

                Vector3 ndc = new Vector3(c.X / c.W, c.Y / c.W, c.Z / c.W);
                PointF screenPoint = ToViewPort(ndc);
                res.Add(new Vector3(screenPoint.X, screenPoint.Y, 1f / c.W));
            }

            return res;
        }

        /// <summary>
        /// Перевод из относительных координат проекции в координаты на экране
        /// </summary>
        /// <param name="vector">Относительные координаты проекции</param>
        /// <returns>Координаты на экране</returns>
        private PointF ToViewPort(Vector3 vector)
        {
            // Преобразование из NDC [-1, 1] в экранные координаты
            return new PointF(width * 0.5f * (1 + vector.X), height * 0.5f * (1 - vector.Y));
        }

        /// <summary>
        /// Проверка видимости грани по её нормали
        /// </summary>
        /// <param name="face">Грань</param>
        /// <returns></returns>
        public bool IsFaceVisible(Face face, Matrix4x4 objMatrix)
        {
            // Рассчет вектора взгляда камеры
            Vector3 cameraForward = Vector3.TransformNormal(Vector3.UnitX, cameraModelMatrix);

            Vector3 faceGskCenter = Vector3.Transform(face.Center, objMatrix);
            Vector3 faceGskNormal = Vector3.TransformNormal(face.normal.direction, objMatrix);

            // Рассчет вектора относительного положения (нормализованного)
            Vector3 deltaPos = (faceGskCenter - position);
            deltaPos /= deltaPos.Length();

            // Вычисление косинуса между вектором расстояния и взглядом камеры
            float dotProductCamera = Vector3.Dot(deltaPos, cameraForward);

            // Вычисление косинуса между вектором расстояния и нормалью
            float dotProductNormal = Vector3.Dot(deltaPos, faceGskNormal);

            if (dotProductCamera >= 0)
                return true;
            else
                return false;
        }

        #endregion
    }
}
