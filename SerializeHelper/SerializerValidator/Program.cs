using Serializer;

var tuple = new Tuple<DateTime>(DateTime.Now);


byte[] buffer = TupleSerializer.Serialize(tuple);
var value = TupleSerializer.Deserialize<DateTime>(buffer);


Console.WriteLine($"Tuple value: {tuple.Item1}");
Console.WriteLine($"Value: {value}");