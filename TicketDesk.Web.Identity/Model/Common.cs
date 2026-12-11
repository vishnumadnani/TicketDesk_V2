using Dapper;
using log4net;
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TicketDesk.Web.Identity.Model
{
    public class Common
    {
        public static void generateline(log4net.ILog log)
        {
            log.Info("---------------------------------------------------------------------------------------------------------------------------------");
        }
        
        public static string FormatSqlParameter(SqlParameter parameter)
        {
            string value;
            string cSharpType = "null";

            if (parameter == null)
            {
                return "NULL PARAMETER";
            }

            if (parameter.Value == null || parameter.Value == DBNull.Value)
            {
                value = "NULL";
            }
            else
            {
                cSharpType = parameter.Value.GetType().Name;

                if (parameter.SqlDbType == SqlDbType.Structured)
                {
                    DataTable dt = parameter.Value as DataTable;

                    if (dt != null)
                    {
                        value = string.Format(
                            "DataTable[Rows={0}, Columns={1}]",
                            dt.Rows.Count,
                            dt.Columns.Count
                        );
                    }
                    else
                    {
                        value = cSharpType;
                    }
                }
                else
                {
                    value = Convert.ToString(parameter.Value);

                    if (string.IsNullOrEmpty(value))
                    {
                        value = "\"\"";
                    }
                    else if (value.Length > 500)
                    {
                        value = value.Substring(0, 500) + "...[TRUNCATED]";
                    }
                }
            }

            return string.Format(
                "{0}={1} [SqlType={2}, CSharpType={3}]",
                parameter.ParameterName,
                value,
                parameter.SqlDbType,
                cSharpType
            );
        }

        public static string FormatSqlDynamicParameter(DynamicParameters parameter)
        {
            if (parameter == null)
            {
                return "NULL PARAMETER";
            }

            var result = new System.Text.StringBuilder();

            foreach (string parameterName in parameter.ParameterNames)
            {
                object parameterValue = parameter.Get<object>(parameterName);
                string value;
                string cSharpType = "null";

                if (parameterValue == null || parameterValue == DBNull.Value)
                {
                    value = "NULL";
                }
                else
                {
                    cSharpType = parameterValue.GetType().Name;

                    if (parameterValue is DataTable dt)
                    {
                        value = string.Format(
                            "DataTable[Rows={0}, Columns={1}]",
                            dt.Rows.Count,
                            dt.Columns.Count);
                    }
                    else
                    {
                        value = Convert.ToString(
                            parameterValue,
                            System.Globalization.CultureInfo.InvariantCulture);

                        if (string.IsNullOrEmpty(value))
                        {
                            value = "\"\"";
                        }
                        else if (value.Length > 500)
                        {
                            value = value.Substring(0, 500) + "...[TRUNCATED]";
                        }
                    }
                }

                if (result.Length > 0)
                {
                    result.AppendLine();
                }

                //result.AppendFormat( "{0}={1} [CSharpType={2}]", parameterName, value, cSharpType);
                result.AppendFormat( "{0}={1} [CSharpType={2}]", parameterName.StartsWith("@") ? parameterName : "@" + parameterName,value, cSharpType);

            }

            return result.ToString();
        }

        public static string GenerateTableVariableSql(DataTable dt, string tableTypeName, string variableName, string msg, ILog log)
        {
            StringBuilder sb = new StringBuilder();
            sb.AppendLine($"DECLARE {variableName} {tableTypeName};");
            foreach (DataRow row in dt.Rows)
            {
                List<string> values = new List<string>();
                foreach (DataColumn column in dt.Columns)
                {
                    object value = row[column];
                    if (value == null || value == DBNull.Value)
                    {
                        values.Add("NULL");
                    }
                    else if (value is string || value is char)
                    {
                        string str = value.ToString()
                            .Replace("'", "''");

                        values.Add($"N'{str}'");
                    }
                    else if (value is DateTime)
                    {
                        DateTime date = (DateTime)value;
                        values.Add(
                            $"'{date:yyyy-MM-dd HH:mm:ss.fff}'");
                    }
                    else if (value is bool)
                    {
                        values.Add((bool)value ? "1" : "0");
                    }
                    else
                    {
                        values.Add(value.ToString());
                    }
                }
                sb.AppendLine(
                    $"INSERT INTO {variableName} VALUES({string.Join(",", values)});");
            }
            log.Info(msg + sb.ToString());
            return sb.ToString();
        }

    }

}
