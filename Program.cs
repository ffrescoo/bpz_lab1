using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Collections.Generic;

namespace HammingCodeProcessor
{
    /// <summary>
    /// Клас для роботи з кодуванням та декодуванням Хемінга
    /// </summary>
    public class HammingEncoder
    {
        private readonly int _chunkSize;

        public HammingEncoder(int chunkSize = 4)
        {
            _chunkSize = chunkSize;
        }

        /// <summary>
        /// Перевірка, чи є число степенем двійки
        /// </summary>
        public static bool CheckPowerTwo(int number)
        {
            return number > 0 && (number & (number - 1)) == 0;
        }

        /// <summary>
        /// Кодування блоку даних за алгоритмом Хемінга
        /// </summary>
        public string ApplyHammingEncoding(string dataBits)
        {
            int inputLength = dataBits.Length;

            // Розрахунок кількості бітів парності
            int parityCount = 0;
            while ((1 << parityCount) < inputLength + parityCount + 1)
            {
                parityCount++;
            }

            int completeLength = inputLength + parityCount;
            char[] result = new char[completeLength];

            // Ініціалізація нулями
            for (int i = 0; i < completeLength; i++)
            {
                result[i] = '0';
            }

            // Розміщення бітів даних
            int sourceIndex = 0;
            for (int position = 1; position <= completeLength; position++)
            {
                if (!CheckPowerTwo(position))
                {
                    result[position - 1] = dataBits[sourceIndex++];
                }
            }

            // Обчислення бітів парності
            for (int pIdx = 0; pIdx < parityCount; pIdx++)
            {
                int parityLocation = 1 << pIdx;
                int parityValue = 0;

                for (int position = 1; position <= completeLength; position++)
                {
                    if ((position & parityLocation) != 0)
                    {
                        parityValue ^= (result[position - 1] - '0');
                    }
                }

                result[parityLocation - 1] = (char)('0' + parityValue);
            }

            return new string(result);
        }

        /// <summary>
        /// Декодування блоку коду Хемінга з виправленням помилок
        /// </summary>
        public (string decoded, bool wasFixed, int errorPosition) ApplyHammingDecoding(string codedInput)
        {
            int codedLength = codedInput.Length;

            // Визначення кількості бітів парності
            int parityCount = 0;
            while ((1 << parityCount) < codedLength + 1)
            {
                parityCount++;
            }

            // Перевірка синдрому помилки
            int errorPosition = 0;
            for (int pIdx = 0; pIdx < parityCount; pIdx++)
            {
                int parityLocation = 1 << pIdx;
                int parityCheck = 0;

                for (int position = 1; position <= codedLength; position++)
                {
                    if ((position & parityLocation) != 0)
                    {
                        parityCheck ^= (codedInput[position - 1] - '0');
                    }
                }

                if (parityCheck != 0)
                {
                    errorPosition |= parityLocation;
                }
            }

            // Виправлення помилки
            char[] fixedData = codedInput.ToCharArray();
            bool wasFixed = false;

            if (errorPosition > 0 && errorPosition <= codedLength)
            {
                fixedData[errorPosition - 1] = fixedData[errorPosition - 1] == '0' ? '1' : '0';
                wasFixed = true;
            }

            // Витягування бітів даних
            StringBuilder extracted = new StringBuilder();
            for (int position = 1; position <= codedLength; position++)
            {
                if (!CheckPowerTwo(position))
                {
                    extracted.Append(fixedData[position - 1]);
                }
            }

            return (extracted.ToString(), wasFixed, errorPosition);
        }
    }

    /// <summary>
    /// Клас для обробки файлів
    /// </summary>
    public class FileProcessor
    {
        private readonly string _sourcePath;
        private readonly int _chunkSize;
        private readonly HammingEncoder _encoder;

        private readonly string _hexPath;
        private readonly string _binPath;
        private readonly string _codedPath;

        public FileProcessor(string sourcePath, int chunkSize = 4)
        {
            _sourcePath = sourcePath;
            _chunkSize = chunkSize;
            _encoder = new HammingEncoder(chunkSize);

            // Генерація шляхів для проміжних файлів
            string nameBase = Path.GetFileNameWithoutExtension(sourcePath);
            string directory = Path.GetDirectoryName(sourcePath) ?? ".";

            _hexPath = Path.Combine(directory, $"{nameBase}.hex");
            _binPath = Path.Combine(directory, $"{nameBase}.bin");
            _codedPath = Path.Combine(directory, $"{nameBase}.ham");
        }

        /// <summary>
        /// Конвертація тексту в шістнадцяткові ASCII коди
        /// </summary>
        public bool ConvertTextToHexadecimal()
        {
            try
            {
                string content = File.ReadAllText(_sourcePath, Encoding.UTF8);
                var hexCodes = content.Select(c => $"{(int)c:X2}");
                File.WriteAllText(_hexPath, string.Join(" ", hexCodes));
                return true;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Помилка при конвертації в HEX: {ex.Message}");
                return false;
            }
        }

        /// <summary>
        /// Конвертація шістнадцяткових кодів у двійкові
        /// </summary>
        public bool ConvertHexadecimalToBits()
        {
            try
            {
                string hexData = File.ReadAllText(_hexPath);
                string[] hexCodes = hexData.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);

                StringBuilder binaryString = new StringBuilder();
                foreach (string hexCode in hexCodes)
                {
                    int value = Convert.ToInt32(hexCode, 16);
                    binaryString.Append(Convert.ToString(value, 2).PadLeft(8, '0'));
                }

                File.WriteAllText(_binPath, binaryString.ToString());
                return true;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Помилка при конвертації в біти: {ex.Message}");
                return false;
            }
        }

        /// <summary>
        /// Кодування двійкових даних кодом Хемінга
        /// </summary>
        public bool EncodeBinaryWithHamming()
        {
            try
            {
                string binaryData = File.ReadAllText(_binPath).Trim();
                List<string> codedBlocks = new List<string>();

                // Розбиття на блоки та кодування
                for (int idx = 0; idx < binaryData.Length; idx += _chunkSize)
                {
                    string dataBlock = binaryData.Substring(idx,
                        Math.Min(_chunkSize, binaryData.Length - idx));

                    // Доповнення останнього блоку нулями
                    if (dataBlock.Length < _chunkSize)
                    {
                        dataBlock = dataBlock.PadRight(_chunkSize, '0');
                    }

                    string codedResult = _encoder.ApplyHammingEncoding(dataBlock);
                    codedBlocks.Add(codedResult);
                }

                File.WriteAllLines(_codedPath, codedBlocks);
                return true;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Помилка при кодуванні Хемінга: {ex.Message}");
                return false;
            }
        }

        /// <summary>
        /// Декодування коду Хемінга у двійкові дані
        /// </summary>
        public bool DecodeHammingToBinary()
        {
            try
            {
                string[] codedLines = File.ReadAllLines(_codedPath);
                StringBuilder extractedBits = new StringBuilder();

                foreach (string textLine in codedLines)
                {
                    string trimmedLine = textLine.Trim();
                    if (!string.IsNullOrEmpty(trimmedLine))
                    {
                        var (decoded, _, _) = _encoder.ApplyHammingDecoding(trimmedLine);
                        extractedBits.Append(decoded);
                    }
                }

                File.WriteAllText(_binPath, extractedBits.ToString());
                return true;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Помилка при декодуванні Хемінга: {ex.Message}");
                return false;
            }
        }

        /// <summary>
        /// Виправлення помилок у коді Хемінга
        /// </summary>
        public bool FixHammingErrors()
        {
            try
            {
                string[] codedLines = File.ReadAllLines(_codedPath);
                List<string> correctedLines = new List<string>();
                int totalErrors = 0;
                int blockCounter = 0;

                foreach (string textLine in codedLines)
                {
                    string trimmedLine = textLine.Trim();
                    if (!string.IsNullOrEmpty(trimmedLine))
                    {
                        blockCounter++;
                        var (decoded, wasFixed, errorLoc) = _encoder.ApplyHammingDecoding(trimmedLine);

                        if (wasFixed)
                        {
                            totalErrors++;
                            Console.WriteLine($"Блок {blockCounter}: знайдена і виправлена помилка на позиції {errorLoc}");

                            // Повторне кодування виправлених даних
                            string recodedResult = _encoder.ApplyHammingEncoding(decoded);
                            correctedLines.Add(recodedResult);
                        }
                        else
                        {
                            correctedLines.Add(trimmedLine);
                        }
                    }
                }

                if (totalErrors == 0)
                {
                    Console.WriteLine("Помилки відсутні. Файл залишається без змін.");
                    return false;
                }

                // Збереження виправленого файлу
                string nameBase = Path.GetFileNameWithoutExtension(_sourcePath);
                string directory = Path.GetDirectoryName(_sourcePath) ?? ".";
                string fixedPath = Path.Combine(directory, $"{nameBase}_corrected.ham");

                File.WriteAllLines(fixedPath, correctedLines);

                Console.WriteLine($"Виправлено помилок: {totalErrors} із {blockCounter} блоків.");
                Console.WriteLine($"Виправлений файл: {fixedPath}");
                return true;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Помилка при виправленні помилок: {ex.Message}");
                return false;
            }
        }

        /// <summary>
        /// Конвертація двійкових даних назад у текст
        /// </summary>
        public bool ConvertBitsToText(string outputPath)
        {
            try
            {
                string binaryData = File.ReadAllText(_binPath).Trim();
                StringBuilder characters = new StringBuilder();

                // Розбиття на байти та конвертація
                for (int idx = 0; idx < binaryData.Length; idx += 8)
                {
                    if (idx + 8 <= binaryData.Length)
                    {
                        string byteBuffer = binaryData.Substring(idx, 8);
                        int asciiValue = Convert.ToInt32(byteBuffer, 2);

                        if (asciiValue > 0) // Пропускаємо нульові байти (padding)
                        {
                            characters.Append((char)asciiValue);
                        }
                    }
                }

                File.WriteAllText(outputPath, characters.ToString(), Encoding.UTF8);
                return true;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Помилка при конвертації в текст: {ex.Message}");
                return false;
            }
        }

        /// <summary>
        /// Повний процес кодування файлу
        /// </summary>
        public bool EncodeFile()
        {
            Console.WriteLine($"Виконується кодування файлу '{_sourcePath}'...");
            Console.WriteLine($"Розмір блоку даних: {_chunkSize} біт");

            if (!ConvertTextToHexadecimal())
                return false;
            Console.WriteLine($"HEX представлення: {_hexPath}");

            if (!ConvertHexadecimalToBits())
                return false;
            Console.WriteLine($"Бінарне представлення: {_binPath}");

            if (!EncodeBinaryWithHamming())
                return false;
            Console.WriteLine($"Код Хемінга: {_codedPath}");

            return true;
        }

        /// <summary>
        /// Повний процес декодування файлу
        /// </summary>
        public bool DecodeFile()
        {
            Console.WriteLine("Виконується відновлення з коду Хемінга...");

            if (!DecodeHammingToBinary())
                return false;

            string nameBase = Path.GetFileNameWithoutExtension(_sourcePath);
            string directory = Path.GetDirectoryName(_sourcePath) ?? ".";
            string outputPath = Path.Combine(directory, $"{nameBase}_restored.txt");

            if (!ConvertBitsToText(outputPath))
                return false;

            Console.WriteLine($"Відновлені дані збережено: {outputPath}");
            return true;
        }
    }

    /// <summary>
    /// Головний клас програми
    /// </summary>
    class Program
    {
        static void DisplayHelp()
        {
            Console.WriteLine(@"
Програма кодування/декодування файлів за схемою ASCII → Binary → Hamming

Використання: HammingCodeProcessor.exe <вхідний_файл> [параметри]

Параметри:
  --restore              Декодувати дані з коду Хемінга
  --correct              Виправити помилки у кодуванні
  --block-size <число>   Величина блоку даних (стандартно: 4)
  --help                 Вивести цю довідку

Приклади використання:
  HammingCodeProcessor.exe document.txt                    # Кодування
  HammingCodeProcessor.exe document.txt --restore          # Декодування
  HammingCodeProcessor.exe document.txt --correct          # Корекція помилок
  HammingCodeProcessor.exe document.txt --block-size 3     # Кодування з блоком 3

Автор: Система кодування Хемінга
");
        }

        static int Main(string[] args)
        {
            try
            {
                // Перевірка аргументів
                if (args.Length == 0 || args.Contains("--help"))
                {
                    DisplayHelp();
                    return 0;
                }

                string inputFile = args[0];
                bool restoreMode = args.Contains("--restore");
                bool correctMode = args.Contains("--correct");
                int blockSize = 4;

                // Пошук параметра block-size
                for (int i = 0; i < args.Length - 1; i++)
                {
                    if (args[i] == "--block-size")
                    {
                        if (!int.TryParse(args[i + 1], out blockSize) || blockSize <= 0 || blockSize > 16)
                        {
                            Console.WriteLine("Помилка: розмір блоку має бути в діапазоні 1-16");
                            return 1;
                        }
                        break;
                    }
                }

                // Перевірка існування файлу
                if (!File.Exists(inputFile))
                {
                    Console.WriteLine($"Помилка: файл '{inputFile}' не знайдено");
                    return 1;
                }

                // Створення процесора файлів
                FileProcessor processor = new FileProcessor(inputFile, blockSize);

                // Виконання операції
                bool success;
                if (restoreMode)
                {
                    success = processor.DecodeFile();
                }
                else if (correctMode)
                {
                    Console.WriteLine("Виконується корекція помилок Хемінга...");
                    success = processor.FixHammingErrors();
                }
                else
                {
                    success = processor.EncodeFile();
                }

                if (success)
                {
                    Console.WriteLine("Процес завершено успішно!");
                    return 0;
                }
                else
                {
                    return 1;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Неочікувана помилка: {ex.Message}");
                return 1;
            }
        }
    }
}