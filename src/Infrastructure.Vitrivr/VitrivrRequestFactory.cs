using System.Text.Json;
using Core;

namespace Infrastructure.Vitrivr;

/// <summary>
/// Creates request bodies for Vitrivr searches.
/// </summary>
public static class VitrivrRequestFactory
{
    public static string BuildRequestBody(SearchQuery query)
    {
        var input = VitrivrQueryInput.From(query);

        var operations = new Dictionary<string, object>
        {
            ["clip"] = new
            {
                field = "clip",
                inputs = new Dictionary<string, string>
                {
                    [input.ClipInputName] = input.Name
                },
                parameters = new
                {
                    limit = query.Limit.ToString(),
                    returnDescriptor = "true"
                }
            }
        };

        var searchOutput = "clip";

        // Combine CLIP and OCR for text searches
        if (query is TextSearchQuery)
        {
            operations["ocr"] = new
            {
                field = "ocr",
                inputs = new Dictionary<string, string>
                {
                    ["txt"] = input.Name
                },
                parameters = new
                {
                    limit = query.Limit.ToString()
                }
            };

            operations["fusion"] = new
            {
                factory = "WeightedScoreFusion",
                inputs = new Dictionary<string, string>
                {
                    ["in0"] = "clip",
                    ["in1"] = "ocr"
                },
                parameters = new
                {
                    weights = "0.7,0.3",
                    p = "1",
                    normalize = "true"
                }
            };

            searchOutput = "fusion";
        }

        operations["relations"] = new
        {
            factory = "RelationExpander",
            inputs = new Dictionary<string, string>
            {
                ["in"] = searchOutput
            },
            parameters = new
            {
                outgoing = "partOf"
            }
        };

        operations["aggregator"] = new
        {
            factory = "ScoreAggregator",
            inputs = new Dictionary<string, string>
            {
                ["in"] = "relations"
            }
        };

        operations["timelookup"] = new
        {
            factory = "FieldLookup",
            inputs = new Dictionary<string, string>
            {
                ["in"] = "aggregator"
            },
            parameters = new
            {
                field = "time",
                keys = "start, end"
            }
        };

        operations["desclookup"] = new
        {
            factory = "FieldLookup",
            inputs = new Dictionary<string, string>
            {
                ["in"] = "timelookup"
            },
            parameters = new
            {
                field = "clip",
                keys = input.DescriptorKey
            }
        };

        operations["filelookup"] = new
        {
            factory = "ObjectFieldLookup",
            inputs = new Dictionary<string, string>
            {
                ["in"] = "desclookup"
            },
            parameters = new
            {
                field = "file",
                predicates = "partOf",
                keys = "path"
            }
        };

        operations["filelookupextended"] = new
        {
            factory = "FieldLookup",
            inputs = new Dictionary<string, string>
            {
                ["in"] = "filelookup"
            },
            parameters = new
            {
                field = "file",
                keys = "path"
            }
        };

        var payload = new
        {
            inputs = input.ToInputs(),
            operations,
            output = "filelookupextended"
        };

        return JsonSerializer.Serialize(payload);
    }
}
