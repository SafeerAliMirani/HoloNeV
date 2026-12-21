using CsvHelper;
using CsvHelper.Configuration;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using UnityEngine;

public class NeuronDataLoader : MonoBehaviour
{
    public string csvFilePath = "Dataset/network.csv";

    public enum DatasetLoadMode { Full, Partial }
    public DatasetLoadMode loadMode = DatasetLoadMode.Full;
    public int partialPoints = 288027;
    public bool randomSampling = false;

    [Range(0.000001f, 0.0001f)]
    public float scaleFactor = 0.0001f;

    public NeuronRenderer neuronRenderer;

    private class NeuronPosition
    {
        public float X { get; set; }
        public float Y { get; set; }
        public float Z { get; set; }
    }

    private class NeuronPositionMap : ClassMap<NeuronPosition>
    {
        public NeuronPositionMap()
        {
            Map(m => m.X).Index(1);
            Map(m => m.Y).Index(2);
            Map(m => m.Z).Index(3);
        }
    }

    void Start()
    {
        Load();
    }

    private void Load()
    {
        try
        {
            string path = Path.Combine(Application.dataPath, csvFilePath);
            var config = new CsvConfiguration(CultureInfo.InvariantCulture)
            {
                HasHeaderRecord = false,
                MissingFieldFound = null
            };

            using var reader = new StreamReader(path);
            using var csv = new CsvReader(reader, config);
            csv.Context.RegisterClassMap<NeuronPositionMap>();

            var records = csv.GetRecords<NeuronPosition>().ToList();
            if (loadMode == DatasetLoadMode.Partial)
                records = (randomSampling ? records.OrderBy(_ => Random.value) : records.AsEnumerable())
                          .Take(partialPoints).ToList();

            Vector3 sum = Vector3.zero;
            foreach (var r in records) sum += new Vector3(r.X, r.Y, r.Z);
            Vector3 center = sum / records.Count;

            var positions = new Vector3[records.Count];
            for (int i = 0; i < records.Count; i++)
                positions[i] = (new Vector3(records[i].X, records[i].Y, records[i].Z) - center) * scaleFactor;

            if (neuronRenderer != null)
                neuronRenderer.InitializeNeurons(positions);
        }
        catch (System.Exception e)
        {
            Debug.LogError($"NeuronDataLoader: {e.Message}");
        }
    }

    public void SetDatasetMode(DatasetLoadMode mode, int points = 0)
    {
        loadMode = mode;
        if (points > 0) partialPoints = points;
        Load();
    }
}
