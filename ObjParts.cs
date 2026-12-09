using System.Collections.Generic;
using System.Numerics;

namespace Render3D
{
    /// <summary>
    /// Класс вершины
    /// </summary>
    public class Vertice
    {
        public Vertice() { }

        public Vertice(float x, float y, float z)
        {
            position = new Vector3(x, y, z);
        }

        public Vertice(Vector3 position)
        {
            this.position = position;
        }

        /// <summary>
        /// Координаты вершины
        /// </summary>
        public Vector3 position;
    }

    /// <summary>
    /// Класс нормали
    /// </summary>
    public class Normal
    {
        public Normal() { }

        public Normal(float x, float y, float z)
        {
            direction = new Vector3(x, y, z);
        }

        public Normal(Vector3 direction)
        {
            this.direction = direction;
        }

        /// <summary>
        /// Направление нормали
        /// </summary>
        public Vector3 direction;
    }

    /// <summary>
    /// Класс треугольной грани
    /// </summary>
    public class Face
    {
        public Face() { }

        public Face(List<Vertice> vertices, Normal _normal)
        {
            this.vertices = vertices;
            normal = _normal;
        }

        private List<Vertice> vertices = new List<Vertice>();
        /// <summary>
        /// Вершины грани
        /// </summary>
        public List<Vertice> Vertices
        {
            set
            {
                vertices = value;
                center = null;
            }
            get { return vertices; }
        }

        /// <summary>
        /// Нормаль грани
        /// </summary>
        public Normal normal = new Normal();

        /// <summary>
        /// Название цвета грани
        /// </summary>
        public string faceColor = "";

        private Vector3? center = null;
        /// <summary>
        /// Центр грани
        /// </summary>
        public Vector3 Center
        {
            get
            {
                if (center.HasValue)
                    return center.Value;
                else
                {
                    center = new Vector3();

                    foreach (var item in vertices)
                        center += item.position;

                    center /= vertices.Count;

                    return center.Value;
                }
            }
        }
    }
}