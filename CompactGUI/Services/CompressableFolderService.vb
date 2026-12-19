Imports System.Collections.ObjectModel
Imports System.Threading

Imports CompactGUI.Core
Imports CompactGUI.Core.Settings

'Imports Microsoft.CodeAnalysis.Diagnostics

Imports Microsoft.Extensions.Logging

Public Class CompressableFolderService


    Private Shared ReadOnly CompactorLogger As ILogger = Application.GetService(Of ILogger(Of Compactor))()
    Private Shared ReadOnly UncompactorLogger As ILogger = Application.GetService(Of ILogger(Of Uncompactor))()
    Private Shared ReadOnly AnalyserLogger As ILogger = Application.GetService(Of ILogger(Of Analyser))()

    Private folderTokens As New Dictionary(Of CompressableFolder, CancellationTokenSource)


    Public Async Function CompressFolder(folder As CompressableFolder) As Task(Of Boolean)
        Dim bypassLowSpaceProtection = Application.GetService(Of ISettingsService).AppSettings.BypassLowSpaceProtection
        If Not bypassLowSpaceProtection AndAlso folder.HasInsufficientFreeSpace Then Return False

        folder.Compressor = New Compactor(folder.FolderName, WOFHelper.WOFConvertCompressionLevel(folder.CompressionOptions.SelectedCompressionMode), GetSkipList(folder), folder.Analyser, bypassLowSpaceProtection, CompactorLogger, Application.GetService(Of ISettingsService).DataFolder)
        Return Await RunCompressionAsync(folder, folder.Compressor, True)


    End Function


    Public Async Function UncompressFolder(folder As CompressableFolder) As Task(Of Boolean)

        If Not Application.GetService(Of ISettingsService).AppSettings.BypassLowSpaceProtection AndAlso folder.HasInsufficientFreeSpaceForUncompression Then Return False

        Dim compressedFilesList = folder.AnalysisResults.Where(Function(rs) rs.CompressedSize < rs.UncompressedSize).Select(Of String)(Function(f) f.FileName).ToList
        folder.Compressor = New Uncompactor(compressedFilesList, UncompactorLogger)
        Return Await RunCompressionAsync(folder, folder.Compressor, isCompressing:=False)


    End Function

    Private Async Function RunCompressionAsync(folder As CompressableFolder, compressor As ICompressor, isCompressing As Boolean) As Task(Of Boolean)
        folder.FolderActionState = ActionState.Working
        folder.IsCancelling = False
        folder.ActiveFileOperations = 0

        CancelEstimation(folder)
        Dim cts = New CancellationTokenSource()
        folderTokens(folder) = cts

        Try

            Dim progress As IProgress(Of CompressionProgress) = New Progress(Of CompressionProgress)(Sub(x)
                                                                                                         folder.CompressionProgress = x
                                                                                                         UpdateActiveCompressionFiles(folder, x.ActiveFiles)
                                                                                                     End Sub)

            progress.Report(New CompressionProgress(0, ""))

            Dim res = Await compressor.RunAsync(progress, GetThreadCount(folder))

            If Not res Then
                folder.FolderActionState = ActionState.Idle
                folder.IsFreshlyCompressed = False
                Return False
            End If

            If isCompressing Then
                folder.FolderActionState = ActionState.Results
                folder.IsFreshlyCompressed = res
            Else
                folder.FolderActionState = ActionState.Idle
                folder.IsFreshlyCompressed = False
                Await AnalyseFolderAsync(folder)
            End If
            Return res

        Finally

            folder.IsCancelling = False
            folder.ActiveFileOperations = 0
            UpdateActiveCompressionFiles(folder, Array.Empty(Of String)())
            compressor.Dispose()
            ReleaseToken(folder, cts)

        End Try

    End Function


    Public Async Function AnalyseFolderAsync(folder As CompressableFolder) As Task(Of Integer)

        folder.FolderActionState = ActionState.Analysing
        CancelEstimation(folder)

        Dim cts = New CancellationTokenSource()
        folderTokens(folder) = cts
        Dim token = cts.Token

        Try


            folder.Analyser?.Dispose()
            folder.Analyser = New Analyser(folder.FolderName, AnalyserLogger)

            If Not Core.SharedMethods.HasDirectoryWritePermission(folder.FolderName) Then
                folder.FolderActionState = ActionState.Idle
                Return -1
            End If

            Dim retAnalysisResults = Await folder.Analyser.GetAnalysedFilesAsync(token)
            If cts.IsCancellationRequested Then
                folder.FolderActionState = ActionState.Idle
                Return 1
            End If

            folder.AnalysisResults = New ObservableCollection(Of AnalysedFileDetails)(retAnalysisResults)
            folder.UncompressedBytes = folder.Analyser.UncompressedBytes
            folder.CompressedBytes = folder.Analyser.CompressedBytes
            folder.IsDirectStorage = folder.Analyser.IsDirectStorage
            folder.HasInsufficientFreeSpace = Not HasSufficientFreeSpace(folder)
            folder.HasInsufficientFreeSpaceForUncompression = Not HasSufficientFreeSpaceForUncompression(folder)

            If folder.Analyser.ContainsCompressedFiles OrElse folder.IsFreshlyCompressed Then
                folder.FolderActionState = ActionState.Results
            Else
                folder.FolderActionState = ActionState.Idle
            End If
            folder.PoorlyCompressedFiles = folder.Analyser.GetPoorlyCompressedExtensions()

            Return 0

        Finally
            ReleaseToken(folder, cts)
        End Try
    End Function

    Public Overridable Async Function GetEstimatedCompression(folder As CompressableFolder) As Task
        folder.IsGettingEstimate = True

        CancelEstimation(folder)
        Dim cts = New CancellationTokenSource()
        folderTokens(folder) = cts

        Try
            Dim estimator As New Estimator
            Dim estimatedData As List(Of (AnalysedFile As AnalysedFileDetails, CompressionRatio As Single)) = Nothing

            Try
                estimatedData = Await Task.Run(Function() estimator.EstimateCompression(folder.AnalysisResults.ToList, IsHDD(folder), GetThreadCount(folder), Core.SharedMethods.GetClusterSize(folder.FolderName), cts.Token))

            Catch ex As AggregateException
                folder.IsGettingEstimate = False
                Return
            End Try

            For Each item In estimatedData
                If item.CompressionRatio >= 0.98 AndAlso item.AnalysedFile.FileName <> "" Then
                    folder.WikiPoorlyCompressedFiles.Add(item.AnalysedFile.FileName)
                End If
            Next

            Dim estimatedAfterBytes = estimatedData.Sum(Function(x) x.AnalysedFile.UncompressedSize * x.CompressionRatio)

            'This is absolutely stupid

            Dim X4KResult As New CompressionResult
            X4KResult.CompType = CompressionMode.XPRESS4K
            X4KResult.BeforeBytes = folder.UncompressedBytes
            X4KResult.AfterBytes = Math.Min(estimatedAfterBytes * 1.01, folder.UncompressedBytes)
            X4KResult.TotalResults = 1

            Dim X8KResult As New CompressionResult
            X8KResult.CompType = CompressionMode.XPRESS8K
            X8KResult.BeforeBytes = folder.UncompressedBytes
            X8KResult.AfterBytes = Math.Min(estimatedAfterBytes * 1.0, folder.UncompressedBytes)
            X8KResult.TotalResults = 1

            Dim X16KResult As New CompressionResult
            X16KResult.CompType = CompressionMode.XPRESS16K
            X16KResult.BeforeBytes = folder.UncompressedBytes
            X16KResult.AfterBytes = Math.Min(estimatedAfterBytes * 0.98, folder.UncompressedBytes)
            X16KResult.TotalResults = 1

            Dim LZXResult As New CompressionResult
            LZXResult.CompType = CompressionMode.LZX
            LZXResult.BeforeBytes = folder.UncompressedBytes
            LZXResult.AfterBytes = Math.Min(estimatedAfterBytes * 0.95, folder.UncompressedBytes)
            LZXResult.TotalResults = 1

            folder.WikiCompressionResults = New WikiCompressionResults(New List(Of CompressionResult) From {X4KResult, X8KResult, X16KResult, LZXResult})

            folder.IsGettingEstimate = False


            folder.NotifyPropertyChanged(NameOf(folder.WikiCompressionResults))
            folder.NotifyPropertyChanged(NameOf(folder.WikiPoorlyCompressedFiles))
            folder.NotifyPropertyChanged(NameOf(folder.WikiPoorlyCompressedFilesCount))
            folder.NotifyPropertyChanged(NameOf(folder.IsGettingEstimate))

        Finally
            ReleaseToken(folder, cts)
        End Try
    End Function
    Public Sub CancelEstimation(folder As CompressableFolder)
        If folderTokens.ContainsKey(folder) AndAlso Not folderTokens(folder).IsCancellationRequested Then
            folderTokens(folder).Cancel()
        End If
    End Sub


    Public Shared Function GetThreadCount(folder As CompressableFolder) As Integer
        Dim threadCount As Integer = Application.GetService(Of ISettingsService).AppSettings.MaxCompressionThreads
        If Application.GetService(Of ISettingsService).AppSettings.LockHDDsToOneThread Then
            Dim HDDType As DiskDetector.Models.HardwareType = GetDiskType(folder)
            If HDDType = DiskDetector.Models.HardwareType.Hdd Then
                threadCount = 1
            End If
        End If
        Return threadCount
    End Function

    Public Shared Function GetDiskType(folder As CompressableFolder) As DiskDetector.Models.HardwareType
        If folder.FolderName Is Nothing Then Return DiskDetector.Models.HardwareType.Unknown
        Try
            Return DiskDetector.Detector.DetectDrive(folder.FolderName.First, DiskDetector.Models.QueryType.RotationRate).HardwareType
        Catch ex As Exception
            Return DiskDetector.Models.HardwareType.Unknown
        End Try
    End Function

    Public Shared Function IsHDD(folder As CompressableFolder) As Boolean
        Dim HDDType As DiskDetector.Models.HardwareType = GetDiskType(folder)
        Return HDDType = DiskDetector.Models.HardwareType.Hdd
    End Function

    Private Function GetSkipList(folder As CompressableFolder) As String()
        ' Master toggle: when off, nothing is skipped regardless of configured sources.
        If Not folder.CompressionOptions.SkipListEnabled Then
            Return Array.Empty(Of String)()
        End If

        ' A configured (non-null) per-folder list is authoritative: whatever is saved (even empty) is the priority
        If folder.CompressionOptions.SkipList IsNot Nothing Then
            Return folder.CompressionOptions.SkipList.ToArray
        End If

        Dim exclist As String() = Array.Empty(Of String)()

        If folder.CompressionOptions.SkipPoorlyCompressedFileTypes AndAlso Application.GetService(Of ISettingsService).AppSettings.NonCompressableList.Count <> 0 Then
            'Debug.WriteLine("Adding non-compressable list to exclusion list")
            exclist = exclist.Union(Application.GetService(Of ISettingsService).AppSettings.NonCompressableList).ToArray
        End If
        If folder.CompressionOptions.SkipUserSubmittedFiletypes AndAlso folder.WikiPoorlyCompressedFiles?.Count <> 0 Then
            'Debug.WriteLine("Adding estimator poorly compressed list to exclusion list")
            exclist = exclist.Union(folder.WikiPoorlyCompressedFiles).ToArray
        End If

        Return exclist
    End Function

    Private Shared Sub UpdateActiveCompressionFiles(folder As CompressableFolder, fileNames As String())
        If Not Application.Current.Dispatcher.CheckAccess() Then
            Application.Current.Dispatcher.BeginInvoke(Sub() UpdateActiveCompressionFiles(folder, fileNames))
            Return
        End If

        Dim activeFiles = folder.ActiveCompressionFiles

        For Each activeFile In activeFiles
            activeFile.IsActive = fileNames.Contains(activeFile.FileName)
        Next

        For Each fileName In fileNames
            If activeFiles.Any(Function(activeFile) activeFile.IsActive AndAlso activeFile.FileName = fileName) Then Continue For

            Dim availableSlot = activeFiles.FirstOrDefault(Function(activeFile) Not activeFile.IsActive)
            If availableSlot Is Nothing Then
                activeFiles.Add(New ActiveCompressionFile With {.FileName = fileName, .DisplayName = fileName.Replace(folder.FolderName, ""), .IsActive = True})
            Else
                availableSlot.FileName = fileName
                availableSlot.DisplayName = fileName.Replace(folder.FolderName, "")
                availableSlot.IsActive = True
            End If
        Next

        Dim visibleFiles = activeFiles.Where(Function(activeFile) activeFile.IsActive).Take(5).ToList()
        Dim displayedFiles = folder.VisibleActiveCompressionFiles

        For index = displayedFiles.Count - 1 To 0 Step -1
            If Not visibleFiles.Contains(displayedFiles(index)) Then displayedFiles.RemoveAt(index)
        Next

        For Each visibleFile In visibleFiles
            If Not displayedFiles.Contains(visibleFile) Then displayedFiles.Add(visibleFile)
        Next

        folder.AdditionalActiveCompressionFileCount = Math.Max(0, activeFiles.Where(Function(activeFile) activeFile.IsActive).Count() - visibleFiles.Count)
    End Sub

    Public Function HasSufficientFreeSpace(folder As CompressableFolder) As Boolean
        Dim compressionAlgorithm = WOFHelper.WOFConvertCompressionLevel(folder.CompressionOptions.SelectedCompressionMode)
        Return Core.SharedMethods.HasSufficientFreeSpaceForCompression(folder.FolderName, folder.AnalysisResults, compressionAlgorithm, GetSkipList(folder), Application.GetService(Of ISettingsService).DataFolder)
    End Function

    Public Function HasSufficientFreeSpaceForUncompression(folder As CompressableFolder) As Boolean
        Return Core.SharedMethods.HasSufficientFreeSpaceForCompression(folder.FolderName, folder.AnalysisResults, WOFCompressionAlgorithm.NO_COMPRESSION, Array.Empty(Of String)())
    End Function

    Private Sub ReleaseToken(folder As CompressableFolder, cts As CancellationTokenSource)
        Dim current As CancellationTokenSource = Nothing

        If folderTokens.TryGetValue(folder, current) AndAlso
           ReferenceEquals(current, cts) Then
            folderTokens.Remove(folder)
        End If

        cts.Dispose()
    End Sub


End Class
