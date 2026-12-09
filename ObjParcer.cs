using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using System;

namespace Render3D
{
    /// <summary>
    /// Парсер OBJ файлов
    /// </summary>
    public static class ObjParser
    {
        /// <summary>
        /// Загрузка всех материалов из файла .mtl
        /// </summary>
        /// <param name="filePath">Путь к файлу</param>
        /// <returns>Словарь материалов из файла</returns>
        public static Dictionary<string, Color> LoadMaterialsFromFile(string filePath)
        {
            Dictionary<string, Color> materialsLibrary = new Dictionary<string, Color>();

            if (File.Exists(filePath))
            {
                string[] lines = File.ReadAllText(filePath).Split(new char[] { '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries);

                // Номер считываемой строки для вывода исключений
                int linenum = 0;

                // Название текущего материала
                string curMaterial = "";

                try
                {
                    foreach (var line in lines)
                    {
                        linenum++;
                        string[] parts = line.Trim().Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
                        if (parts.Length == 0 || parts[0].StartsWith("#"))
                            continue;

                        switch (parts[0].ToLower())
                        {
                            // Название материала. Оно пишется вначале, поэтому все остальные действия будут относиться к нему
                            // пока не появится новый маериал
                            case "newmtl":
                                if (parts.Length < 2) throw new Exception($"Отсутствует название материала в поле \"newmtl\" на строке {linenum}");
                                curMaterial = parts[1];
                                materialsLibrary.Add(
                                    curMaterial,
                                    Color.FromArgb((int)(0.8 * 255), (int)(0.8 * 255), (int)(0.8 * 255)) // По умолчанию устанавливается серый цвет
                                    );
                                break;

                            // Блеск
                            case "ns":
                                //if (parts.Length < 2) throw new Exception($"Отсутствует величина блеска в поле \"Ns\" на строке {linenum}");
                                break;

                            // Цвет внешнего освещения
                            case "ka":
                                //if (parts.Length < 4) throw new Exception($"Отсутствуют данные внешнего освещения в поле \"Ka\" на строке {linenum}");
                                break;

                            // Диффузный (основной) цвет
                            case "kd":
                                if (parts.Length < 4) throw new Exception($"Отсутствуют данные диффузного цвета в поле \"Kd\" на строке {linenum}");
                                byte r = (byte)(float.Parse(parts[1], System.Globalization.CultureInfo.InvariantCulture) * 255);
                                byte g = (byte)(float.Parse(parts[2], System.Globalization.CultureInfo.InvariantCulture) * 255);
                                byte b = (byte)(float.Parse(parts[3], System.Globalization.CultureInfo.InvariantCulture) * 255);

                                // Сохранение альфы на случай, если она была ранее настроена
                                byte oldAlp = materialsLibrary[curMaterial].A;
                                materialsLibrary[curMaterial] = Color.FromArgb(oldAlp, r, g, b);
                                break;

                            // Цвет зеркального освещения
                            case "ks":
                                //if (parts.Length < 4) throw new Exception($"Отсутствуют данные зеркального освещения в поле \"Ks\" на строке {linenum}");
                                break;

                            // ???
                            case "ke":
                                //if (parts.Length < 4) throw new Exception($"Отсутствуют данные в поле \"Ke\" на строке {linenum}");
                                break;

                            // Показатель преломления
                            case "ni":
                                //if (parts.Length < 2) throw new Exception($"Отсутствуют данные показателя преломления в поле \"Ni\" на строке {linenum}");
                                break;

                            // Прозрачность
                            case "d":
                                if (parts.Length < 2) throw new Exception($"Отсутствуют данные показателя прозрачности в поле \"d\" на строке {linenum}");

                                byte a = (byte)(float.Parse(parts[1], System.Globalization.CultureInfo.InvariantCulture) * 255);

                                // Сохранение цветов на случай, если они были ранее настроены
                                byte oldR = materialsLibrary[curMaterial].R;
                                byte oldG = materialsLibrary[curMaterial].G;
                                byte oldB = materialsLibrary[curMaterial].B;
                                materialsLibrary[curMaterial] = Color.FromArgb(a, oldR, oldG, oldB);
                                break;

                            // ???
                            case "illum":
                                //if (parts.Length < 2) throw new Exception($"Отсутствуют данные в поле \"illum\" на строке {linenum}");
                                break;

                            default:
                                break;
                        }
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Ошибка загрузки файла материалов. Строка {linenum}.\n{lines[linenum - 1]}\n{ex.Message}", "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }

            }

            return materialsLibrary;
        }

        /// <summary>
        /// Загрузка всех объектов из файла .obj
        /// ВНИМАНИЕ!
        /// При загрузке OBJ из Blender или другого ПО обращайте внимание на положение осей
        /// </summary>
        /// <param name="filePath">Путь к файлу</param>
        /// <returns>Словарь объектов из файла</returns>
        /// <exception cref="FileNotFoundException"></exception>
        public static (Dictionary<string, Object3D>, Dictionary<string, Color>) LoadObjectsFromFile(string filePath)
        {
            if (!File.Exists(filePath))
                throw new FileNotFoundException(filePath);

            string[] lines = File.ReadAllText(filePath).Split(new char[] { '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries);

            Dictionary<string, Object3D> result = new Dictionary<string, Object3D>();
            Dictionary<string, Color> materialsLibrary = new Dictionary<string, Color>();

            // Название текущего объекта
            string curObject = "";

            // Название текущего материала
            string curMaterial = "";

            // Номер считываемой строки для вывода исключений
            int linenum = 0;

            // Счетчик созданных вершин для правильной индексации вершин у нескольких объектов
            int verticeCount = 0;
            int verticeStart = 0;

            int normalsCount = 0;
            int normalsStart = 0;

            try
            {
                foreach (var line in lines)
                {
                    float x, y, z;

                    linenum++;
                    string[] parts = line.Trim().Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
                    if (parts.Length == 0 || parts[0].StartsWith("#"))
                        continue;

                    switch (parts[0].ToLower())
                    {
                        // Библиотека материалов (если файл не найден, материалы не загрузятся и не выдадут исключение
                        case "mtllib":
                            materialsLibrary = LoadMaterialsFromFile(Path.GetDirectoryName(filePath) + "\\" + parts[1]);
                            break;

                        // Название объекта. Оно пишется вначале, поэтому все остальные действия будут относиться к нему
                        // пока не появится новый объект
                        case "o":
                            if (parts.Length < 2) throw new Exception($"Отсутствует название объекта в поле \"o\" на строке {linenum}");
                            curObject = parts[1];
                            if (result.ContainsKey(curObject))
                            {
                                int dotInd = curObject.IndexOf('.');
                                if (dotInd != -1)
                                {
                                    string numPart = curObject.Substring(dotInd + 1);
                                    if (int.TryParse(numPart, out int num))
                                    {
                                        string numstr = num.ToString();
                                        while (numstr.Length < 3)
                                            numstr = 0 + numstr;
                                        string newName = curObject.Substring(0, dotInd) + numstr;
                                        curObject = newName;
                                    }
                                }
                                else
                                {
                                    curObject += ".001";
                                }
                            }
                            result.Add(curObject, new Object3D() { name = curObject });
                            verticeStart = verticeCount;
                            normalsStart = normalsCount;
                            break;

                        // Вершина
                        case "v":
                            if (parts.Length < 4) throw new Exception($"Отсутствуют координаты вершины в поле \"v\" на строке {linenum}");
                            x = float.Parse(parts[1], System.Globalization.CultureInfo.InvariantCulture);
                            y = float.Parse(parts[2], System.Globalization.CultureInfo.InvariantCulture);
                            z = float.Parse(parts[3], System.Globalization.CultureInfo.InvariantCulture);
                            result[curObject].vertices.Add(new Vertice(x, y, z));
                            verticeCount++;
                            break;

                        // Нормаль
                        case "vn":
                            if (parts.Length < 4) throw new Exception($"Отсутствуют координаты нормали в поле \"vn\" на строке {linenum}");
                            x = float.Parse(parts[1], System.Globalization.CultureInfo.InvariantCulture);
                            y = float.Parse(parts[2], System.Globalization.CultureInfo.InvariantCulture);
                            z = float.Parse(parts[3], System.Globalization.CultureInfo.InvariantCulture);
                            result[curObject].normals.Add(new Normal(x, y, z));
                            normalsCount++;
                            break;

                        // Материал грани
                        case "usemtl":
                            if (parts.Length < 2) throw new Exception($"Отсутствует название материала в поле \"usemtl\" на строке {linenum}");
                            if (materialsLibrary.Keys.Count > 0 && materialsLibrary.ContainsKey(parts[1]))
                                curMaterial = parts[1];
                            break;

                        // Грань
                        case "f":
                            if (parts.Length < 4) throw new Exception($"Отсутствуют параметры граней в поле \"f\" на строке {linenum}");
                            List<int> vertInds = new List<int>();
                            int normal = -1;
                            for (int p = 1; p < parts.Length; p++)
                            {
                                string[] facePoint = parts[p].Split('/');
                                vertInds.Add(int.Parse(facePoint[0]) - 1 - verticeStart);
                                if (normal == -1)
                                    normal = int.Parse(facePoint[2]) - 1 - normalsStart;
                            }

                            result[curObject].MakeFace(normal, vertInds, curMaterial);
                            break;

                        default:
                            break;
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки файла. Строка {linenum}.\n{lines[linenum - 1]}\n{ex.Message}", "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }

            return (result, materialsLibrary);
        }
    }
}
