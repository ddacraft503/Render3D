using System.Collections.Generic;
using System.Numerics;
using System;

namespace Render3D
{
    public static class Functions3D
    {
        /// <summary>
        /// Матрица преобразования из локальных координат в глобальные
        /// </summary>
        public static Matrix4x4 CreateModelMatrix(
            Vector3 position,
            Vector3 rotation,
            Vector3 scale)
        {
            // Порядок вращения: Y -> Z -> X
            return Matrix4x4.CreateScale(scale) *
                   Matrix4x4.CreateFromAxisAngle(Vector3.UnitY, rotation.Y) *
                   Matrix4x4.CreateFromAxisAngle(Vector3.UnitZ, rotation.Z) *
                   Matrix4x4.CreateFromAxisAngle(Vector3.UnitX, rotation.X) *
                   Matrix4x4.CreateTranslation(position);
        }

        /// <summary>
        /// Матрица преобразования из локальных координат в глобальные
        /// </summary>
        public static Matrix4x4 CreateModelMatrix(
            Vector3 position,
            Quaternion rotation,
            Vector3 scale)
        {
            // Порядок вращения: Y -> Z -> X
            return Matrix4x4.CreateScale(scale) *
                   Matrix4x4.CreateFromQuaternion(rotation) *
                   Matrix4x4.CreateTranslation(position);
        }

        /// <summary>
        /// Линейная интерполяция по двум точкам
        /// </summary>
        /// <param name="x1">X точки 1</param>
        /// <param name="x2">X точки 2</param>
        /// <param name="y1">Y точки 1</param>
        /// <param name="y2">Y точки 2</param>
        /// <param name="x">X вычисляемой точки</param>
        /// <returns>Значение в X</returns>
        public static float Lin(float x1, float x2, float y1, float y2, float x)
        {
            return y1 + (y2 - y1) / (x2 - x1) * (x - x1);
        }

        /// <summary>
        /// Линейная интерполяция по двум точкам
        /// </summary>
        /// <param name="x1">X точки 1</param>
        /// <param name="x2">X точки 2</param>
        /// <param name="y1">Y точки 1</param>
        /// <param name="y2">Y точки 2</param>
        /// <param name="x">X вычисляемой точки</param>
        /// <returns>Значение в X</returns>
        public static int Lin(int x1, int x2, int y1, int y2, int x)
        {
            return (int)(y1 + (float)(y2 - y1) / (x2 - x1) * (x - x1));
        }

        /// <summary>
        /// Линейная интерполяция по известному наклону
        /// </summary>
        /// <param name="x1">X точки 1</param>
        /// <param name="dx">Наклон прямой</param>
        /// <param name="y1">Y точки 1</param>
        /// <param name="x">X вычисляемой точки</param>
        /// <returns>Значение в X</returns>
        public static int Lin(int x1, float dx, int y1, int x)
        {
            return (int)(y1 + dx * (x - x1));
        }

        private static void GetAllIntersections(Vector3 p1, Vector3 p2, FaceDrawArea area)
        {
            // Горизонтальное ребро не пересекает строки развёртки
            if (p1.Y == p2.Y)
                return;

            float yMin = Math.Min(p1.Y, p2.Y);
            float yMax = Math.Max(p1.Y, p2.Y);

            // Строка j покрывается ребром, если yMin <= j + 0.5 < yMax
            int yFrom = (int)Math.Ceiling(yMin - 0.5);
            int yTo = (int)Math.Ceiling(yMax - 0.5) - 1;

            for (int y = yFrom; y <= yTo; y++)
            {
                float scanY = y + 0.5f;
                float t = (scanY - p2.Y) / (p1.Y - p2.Y);
                Vector3 pt = Vector3.Lerp(p2, p1, t);
                pt.Y = scanY; // фиксируем Y точно, без float-дрейфа

                int idx = y - area.yMin;
                if (area.rows[idx] == null)
                    area.rows[idx] = new List<Vector3>(4);
                area.rows[idx].Add(pt);
            }
        }

        public struct FaceDrawArea
        {
            public int yMin;
            public int yMax;
            public List<Vector3>[] rows;
        }

        public static FaceDrawArea CalcFaceDrawArea(List<Vector3> facePoints)
        {
            int yMin = int.MaxValue;
            int yMax = int.MinValue;

            // Первый проход: определение диапазона строк
            for (int p = 0; p < facePoints.Count; p++)
            {
                float y1 = facePoints[p].Y;
                float y2 = facePoints[(p + 1) % facePoints.Count].Y;
                yMin = Math.Min(yMin, (int)Math.Ceiling(Math.Min(y1, y2) - 0.5f));
                yMax = Math.Max(yMax, (int)Math.Ceiling(Math.Max(y1, y2) - 0.5f) - 1);
            }

            FaceDrawArea area = new FaceDrawArea
            {
                yMin = yMin,
                yMax = yMax,
                rows = new List<Vector3>[yMax - yMin + 1]
            };

            // Заполняем массивы нулями или пустыми списками сразу, чтобы избежать null-проверок
            for (int i = 0; i < area.rows.Length; i++)
                area.rows[i] = new List<Vector3>(4);

            // Второй проход: заполнение
            for (int p = 0; p < facePoints.Count; p++)
                GetAllIntersections(facePoints[p], facePoints[(p + 1) % facePoints.Count], area);

            foreach (var row in area.rows)
                row.Sort((a, b) => a.X.CompareTo(b.X));

            return area;
        }
    }
}
