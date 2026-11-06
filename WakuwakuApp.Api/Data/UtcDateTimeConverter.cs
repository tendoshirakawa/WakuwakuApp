using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace WakuwakuApp.Api.Data;

/// <summary>
/// Marks every DateTime read from the database as UTC.
/// </summary>
// 学習メモ: SQL Server の datetime2 は「UTC かどうか」の情報を持たないので、読むと Kind が Unspecified になる。
// そのまま JSON にすると末尾に Z が付かず、ブラウザが現地時刻と勘違いする。ここで UTC と印を付けて防いでいる。
public class UtcDateTimeConverter()
    : ValueConverter<DateTime, DateTime>(
        value => value,
        value => DateTime.SpecifyKind(value, DateTimeKind.Utc));
