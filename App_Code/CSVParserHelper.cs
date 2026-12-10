
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;

public static class CSVParserHelper
{
    public static List<T> CSVToObjectFixed<T>(Stream file,string splitChar,out List<string> errorLog)
    {
        errorLog = new List<string>();
        List<T> result = new List<T>();

        if (file == null || !file.CanRead)
        {
            errorLog.Add("The CSV file cannot be read.");
            return result;
        }

        if (string.IsNullOrEmpty(splitChar))
        {
            errorLog.Add("The CSV delimiter is required.");
            return result;
        }

        try
        {
            if (file.CanSeek)
                file.Position = 0;

            using (System.IO.StreamReader reader = new System.IO.StreamReader(file, System.Text.Encoding.UTF8, true, 1024))
            {
                string headerLine = reader.ReadLine();

                if (headerLine == null)
                {
                    errorLog.Add("The CSV file is empty.");
                    return result;
                }

                // Preserve empty columns in the header.
                string[] headers = headerLine.Split(new string[] { splitChar },StringSplitOptions.None).Select(h => h.Trim().Trim('\uFEFF')).ToArray();

                PropertyInfo[] properties = typeof(T).GetProperties().Where(p => p.CanWrite).ToArray();

                var propertyMap = properties.ToDictionary(p => p.Name,p => p,StringComparer.OrdinalIgnoreCase);

                // Validate template column names.
                foreach (string header in headers)
                {
                    if (!propertyMap.ContainsKey(header))
                    {
                        errorLog.Add("Template column '" + header + "' does not match a property in " + typeof(T).Name + ".");
                    }
                }

                if (errorLog.Count > 0)
                    return result;

                // First four fields are mandatory.
                string[] mandatoryFields =
                {
                    "FirstName",
                    "LastName",
                    "LogonName",
                    "Title"
                };

                // Find the column indexes once.
                Dictionary<string, int> mandatoryIndexes = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

                foreach (string field in mandatoryFields)
                {
                    int index = Array.FindIndex(headers,h => string.Equals(h,field,StringComparison.OrdinalIgnoreCase));

                    if (index < 0)
                    {
                        errorLog.Add("Mandatory column '" + field + "' is missing from the template.");
                    }
                    else
                    {
                        mandatoryIndexes[field] = index;
                    }
                }

                if (errorLog.Count > 0)
                    return result;

                string line;
                int rowNumber = 1;

                while ((line = reader.ReadLine()) != null)
                {
                    rowNumber++;

                    // Ignore completely blank lines.
                    if (string.IsNullOrWhiteSpace(line))
                        continue;

                    // Preserve empty CSV fields.
                    string[] values = line.Split(new string[] { splitChar },StringSplitOptions.None);

                    if (values.Length != headers.Length)
                    {
                        errorLog.Add("Row " + rowNumber + ": Data in the fields may be empty " + "or have extra values.");
                        continue;
                    }

                    // Validate mandatory values before creating the object or returning it for insertion.
                    bool isInvalid = false;

                    foreach (string field in mandatoryFields)
                    {
                        int index = mandatoryIndexes[field];

                        if (string.IsNullOrWhiteSpace(values[index]))
                        {
                            isInvalid = true;
                            break;
                        }
                    }

                    if (isInvalid)
                    {
                        errorLog.Add("Row " + rowNumber + ": Mandatory fields cannot be blank.");
                        continue;
                    }

                    T item = Activator.CreateInstance<T>();

                    try
                    {
                        for (int i = 0; i < headers.Length; i++)
                        {
                            PropertyInfo property = propertyMap[headers[i]];

                            string value = values[i].Trim();

                            // Allow empty optional fields.
                            if (value.Length == 0)
                            {
                                if (property.PropertyType == typeof(string))
                                {
                                    property.SetValue(item, string.Empty, null);
                                }

                                // Nullable properties remain null.
                                // Non-nullable value types keep their default value.
                                continue;
                            }

                            Type targetType = Nullable.GetUnderlyingType(property.PropertyType) ?? property.PropertyType;

                            object convertedValue;

                            if (targetType.IsEnum)
                            {
                                convertedValue = Enum.Parse(targetType, value, true);
                            }
                            else if (targetType == typeof(Guid))
                            {
                                convertedValue = Guid.Parse(value);
                            }
                            else
                            {
                                convertedValue = Convert.ChangeType(value,targetType,CultureInfo.InvariantCulture);
                            }

                            property.SetValue(item, convertedValue, null);
                        }

                        // Only valid, successfully parsed rows are added to the result.
                        result.Add(item);
                    }
                    catch (Exception ex)
                    {
                        errorLog.Add("Row " + rowNumber + ": " + ex.GetBaseException().Message);
                    }
                }
            }
        }
        catch (Exception ex)
        {
            errorLog.Add(ex.GetBaseException().Message);
        }

        return result;
    }
}
