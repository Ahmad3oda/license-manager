using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Collections.Generic;

class Program
{
    static void Main()
    {
        var dtosPath = @"c:\Projects\LicenseManager\LicenseManagerBackend\Application\DTOs";
        var directories = Directory.GetDirectories(dtosPath);
        
        foreach (var dir in directories)
        {
            var files = Directory.GetFiles(dir, "*.cs");
            if (files.Length == 0) continue;
            
            var usings = new HashSet<string>();
            var classContents = new List<string>();
            
            foreach (var file in files)
            {
                var content = File.ReadAllText(file);
                
                var usingMatches = Regex.Matches(content, @"^\s*using\s+[\w\.]+;\s*$", RegexOptions.Multiline);
                foreach (Match m in usingMatches)
                {
                    usings.Add(m.Value.Trim());
                }
                
                var namespaceMatch = Regex.Match(content, @"namespace\s+LicenseManagerBackend\.Application\.DTOs[\w\.]*");
                if (namespaceMatch.Success)
                {
                    int openBraceIndex = content.IndexOf('{', namespaceMatch.Index);
                    int closeBraceIndex = content.LastIndexOf('}');
                    
                    if (openBraceIndex != -1 && closeBraceIndex != -1 && closeBraceIndex > openBraceIndex)
                    {
                        var innerContent = content.Substring(openBraceIndex + 1, closeBraceIndex - openBraceIndex - 1);
                        classContents.Add(innerContent);
                    }
                }
            }
            
            var catName = new DirectoryInfo(dir).Name;
            var outFileName = catName + "Dtos.cs";
            
            if(catName == "Authentication") outFileName = "AuthDtos.cs";
            if(catName == "LicenseRequests") outFileName = "LicenseRequestDtos.cs";
            if(catName == "Licenses") outFileName = "LicenseDtos.cs";
            if(catName == "ContractTemplates") outFileName = "ContractTemplateDtos.cs";
            if(catName == "SerialNumbers") outFileName = "ClientSerialNumberDtos.cs";
            if(catName == "Contracts") outFileName = "ContractDtos.cs";
            if(catName == "Products") outFileName = "ProductDtos.cs";
            if(catName == "Roles") outFileName = "RoleDtos.cs";
            if(catName == "Users") outFileName = "UserDtos.cs";
            if(catName == "Clients") outFileName = "ClientDtos.cs";
            if(catName == "Permissions") outFileName = "PermissionDtos.cs";
            if(catName == "Common") outFileName = "CommonDtos.cs";
            
            var outFileContent = string.Join("\r\n", usings.OrderBy(u => u)) + "\r\n\r\n" +
                                 "namespace LicenseManagerBackend.Application.DTOs\r\n{\r\n" +
                                 string.Join("\r\n", classContents) + "\r\n}\r\n";
                                 
            File.WriteAllText(Path.Combine(dtosPath, outFileName), outFileContent);
            
            Directory.Delete(dir, true);
        }
        
        var globalUsingsPath = @"c:\Projects\LicenseManager\LicenseManagerBackend\GlobalUsings.cs";
        var globalLines = File.ReadAllLines(globalUsingsPath)
            .Where(l => !l.Contains("LicenseManagerBackend.Application.DTOs."))
            .ToList();
        
        if (!globalLines.Contains("global using LicenseManagerBackend.Application.DTOs;"))
        {
            globalLines.Insert(0, "global using LicenseManagerBackend.Application.DTOs;");
        }
        
        File.WriteAllLines(globalUsingsPath, globalLines);
    }
}
