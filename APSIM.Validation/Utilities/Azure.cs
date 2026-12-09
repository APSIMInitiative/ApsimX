using System;
using System.IO;
using Azure.Storage.Blobs;
using System.Reflection;

namespace APSIM.Validation.Utilities;

/// <summary>
/// Handles sending jobs to Azure Cloud Service during APSIM Validation runs.
/// </summary>
public class Azure
{
    private const string SCRIPT_RESOURCE = "APSIM.Validation.workflow.sh";
    private const string SCRIPT_FILE = "workflow.sh";
    private const string PACKAGE_FILE = "upload.tar.zst";

    /// <summary>
    /// 
    /// </summary>
    /// <param name="connection"></param>
    /// <param name="packagePath"></param>
    public static void UploadPackage(string connection, string packagePath)
    {
        Uri sasUri = new Uri(connection);
        BlobContainerClient container = new BlobContainerClient(sasUri);

        using FileStream data = File.OpenRead(packagePath);
        CopyStreamToAzure(container, data, PACKAGE_FILE);

        Assembly assembly = Assembly.GetExecutingAssembly();
        using Stream resource = assembly.GetManifestResourceStream(SCRIPT_RESOURCE);
        CopyStreamToAzure(container, resource, SCRIPT_FILE);
    }

    /// <summary>
    /// 
    /// </summary>
    /// <param name="container"></param>
    /// <param name="stream"></param>
    /// <param name="filename"></param>
    /// <exception cref="Exception"></exception>
    private static void CopyStreamToAzure(BlobContainerClient container, Stream stream, string filename)
    {
        BlobClient blobClient = container.GetBlobClient(Path.GetFileName(filename));
        blobClient.Upload(stream, overwrite: true);
    }
}
