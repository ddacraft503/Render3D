using System.Collections.Generic;
using System.Numerics;

namespace Render3D
{
    /// <summary>
    /// Класс 3D объекта
    /// </summary>
    public class Object3D
    {
        public Object3D() { }

        public Object3D(Vector3 position, Quaternion rotation)
        {
            MoveObject(position, rotation);
        }

        /// <summary>
        /// Имя объекта
        /// </summary>
        public string name = "";
        /// <summary>
        /// Список вершин объекта
        /// </summary>
        public List<Vertice> vertices = new List<Vertice>();
        /// <summary>
        /// Список нормалей, образующих объект
        /// </summary>
        public List<Normal> normals = new List<Normal>();
        /// <summary>
        /// Масштаб объекта
        /// </summary>
        public float scale = 1;

        /// <summary>
        /// Массив граней объекта
        /// </summary>
        public List<Face> faces = new List<Face>();
        /// <summary>
        /// Создает грань по списку вершин и нормали
        /// </summary>
        /// <param name="normalInd"></param>
        /// <param name="verticesIndexes"></param>
        public void MakeFace(int normalInd, List<int> verticesInd, string materialName = "")
        {
            List<Vertice> newVertices = new List<Vertice>();

            foreach (var item in verticesInd)
                newVertices.Add(vertices[item]);

            Face f = new Face(newVertices, normals[normalInd]);

            // Задание цвета грани
            f.faceColor = materialName;

            if (!faces.Contains(f))
                faces.Add(f);
        }

        private Vector3 position = Vector3.Zero;
        /// <summary>
        /// Положение объекта в глобальной СК
        /// </summary>
        public Vector3 Position { get { return position; } }

        private Quaternion rotation = Quaternion.Identity;
        /// <summary>
        /// Кватернион поворота из связанной СК в глобальную СК объекта
        /// </summary>
        public Quaternion Rotation { get { return rotation; } }

        private Vector3? center;
        /// <summary>
        /// Центр геометрии в ГСК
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

                    foreach (var item in faces)
                        center += item.Center;

                    center /= faces.Count;

                    return center.Value;
                }
            }
        }

        public Vector3 CenterGSK { get { return Vector3.Transform(Center, modelMatrix); } }

        /// <summary>
        /// Изменение положение и поворота объекта
        /// </summary>
        /// <param name="position">Позиция объекта</param>
        /// <param name="rotation">Кватернион объекта</param>
        public void MoveObject(Vector3 position, Quaternion rotation)
        {
            this.position = position;
            this.rotation = rotation;

            CalcObjectMatrix();
        }

        private Matrix4x4 modelMatrix = Matrix4x4.Identity;
        /// <summary>
        /// Матрица перевода из локальной СК в глобальную СК
        /// </summary>
        public Matrix4x4 ModelMatrix { get { return modelMatrix; } }

        private void CalcObjectMatrix()
        {
            modelMatrix = Functions3D.CreateModelMatrix(position, rotation, Vector3.One * scale);
        }

        /// <summary>
        /// Переводит все грани объекта в глобальную СК
        /// </summary>
        /// <returns>Список граней в глобальной СК</returns>
        public List<Face> GetFacesInGlobalSK()
        {
            List<Face> res = new List<Face>();

            foreach (var face in faces)
            {
                List<Vertice> gskVertices = new List<Vertice>();

                foreach (var item in face.Vertices)
                    gskVertices.Add(new Vertice(Vector3.Transform(item.position, modelMatrix)));
                Normal gskNormal = new Normal(Vector3.TransformNormal(face.normal.direction, modelMatrix));

                res.Add(new Face(gskVertices, gskNormal) { faceColor = face.faceColor });
            }

            return res;
        }
    }
}
