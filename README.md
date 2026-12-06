# NTon.FEC.RaptorQ

NTon.FEC.RaptorQ is a .NET implementation of RaptorQ forward error correction (FEC) as specified by [RFC 6330](https://datatracker.ietf.org/doc/html/rfc6330).

The package is available on [NuGet](https://www.nuget.org/packages/NTon.FEC.RaptorQ).

## Requirements

- .NET 10 SDK or later
- Applications targeting `net10.0` or later

## Usage

Create an encoder and decoder with the same symbol size, add source or repair symbols to the decoder, and decode the original data:

```csharp
var data = new byte[] { 1, 2, 3, 4, 5, 6 };
var raptorQ = new RaptorQ(3);
var encoder = raptorQ.CreateEncoder(data);
var decoder = raptorQ.CreateDecoder(data.Length);

for (var id = 0; id < encoder.Parameters.NumberOfSymbols; id++)
    decoder.AddSymbol(id, encoder.GenerateSymbol(id));

byte[] decoded = decoder.Decode();
```

## Benchmarks

Navigate to directory `NTon.FEC.RaptorQ.Benchmark` and execute `dotnet run -c Release`.

```shell
cd NTon.FEC.RaptorQ.Benchmark

dotnet run -c Release
```

## License

This project is licensed under the [Apache License 2.0](LICENSE).