using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace E_Tax
{
    /// <summary>
    /// Đọc "thttlphi" (tổng tiền phí) chấp nhận mảng số, mảng chuỗi số hoặc mảng object có "tphi";
    /// phần tử không đọc được thì bỏ qua thay vì làm hỏng cả trang kết quả.
    /// </summary>
    public sealed class FeeListConverter : JsonConverter<List<decimal?>?>
    {
        public override List<decimal?>? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            if (reader.TokenType == JsonTokenType.Null) return null;
            if (reader.TokenType != JsonTokenType.StartArray)
            {
                reader.Skip();
                return null;
            }

            var list = new List<decimal?>();
            while (reader.Read() && reader.TokenType != JsonTokenType.EndArray)
            {
                switch (reader.TokenType)
                {
                    case JsonTokenType.Number:
                        list.Add(reader.GetDecimal());
                        break;
                    case JsonTokenType.String:
                        if (decimal.TryParse(reader.GetString(), NumberStyles.Number, CultureInfo.InvariantCulture, out var s))
                            list.Add(s);
                        break;
                    case JsonTokenType.Null:
                        list.Add(null);
                        break;
                    case JsonTokenType.StartObject:
                        using (var doc = JsonDocument.ParseValue(ref reader))
                        {
                            if (doc.RootElement.TryGetProperty("tphi", out var fee))
                            {
                                if (fee.ValueKind == JsonValueKind.Number) list.Add(fee.GetDecimal());
                                else if (fee.ValueKind == JsonValueKind.String &&
                                         decimal.TryParse(fee.GetString(), NumberStyles.Number, CultureInfo.InvariantCulture, out var fs))
                                    list.Add(fs);
                            }
                        }
                        break;
                    default:
                        reader.Skip();
                        break;
                }
            }
            return list;
        }

        public override void Write(Utf8JsonWriter writer, List<decimal?>? value, JsonSerializerOptions options)
        {
            if (value == null)
            {
                writer.WriteNullValue();
                return;
            }
            writer.WriteStartArray();
            foreach (var v in value)
            {
                if (v.HasValue) writer.WriteNumberValue(v.Value);
                else writer.WriteNullValue();
            }
            writer.WriteEndArray();
        }
    }
}
