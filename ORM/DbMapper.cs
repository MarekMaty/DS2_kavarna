using System.Data;

namespace DS2_Kavarna.ORM;

// Pomocné metody pro hydrataci doménových objektů z DataReaderu (základ ORM mapování)
public static class DbMapper
{
    public static T? ReadOne<T>(IDataReader reader, Func<IDataReader, T> map)
    {
        return reader.Read() ? map(reader) : default;
    }

    public static List<T> ReadAll<T>(IDataReader reader, Func<IDataReader, T> map)
    {
        var list = new List<T>();
        while (reader.Read())
            list.Add(map(reader));
        return list;
    }
}
