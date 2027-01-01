interface SeaShenzhenBillUploadError {
    RowNo: number;
    JetfSerial: string;
    FailReason: string;
}

interface SeaShenzhenBillWarning {
    JetfSerial: string;
    Reason: string;
}

interface SeaShenzhenBillUploadResponse {
    status: string;
    msg: string;
    ReturnObject?: {
        fileGuid?: string;
        fileName?: string;
        Warnings?: SeaShenzhenBillWarning[];
        Errors?: SeaShenzhenBillUploadError[];
    };
}

interface SeaShenzhenBillScope extends ng.IScope {
    form: {
        clearanceDateStart: Date | null;
        clearanceDateEnd: Date | null;
    };
    datePopups: { start: boolean; end: boolean };
    dateOptions: any;
    uploading: boolean;
    message: string;
    error: string;
    warnings: SeaShenzhenBillWarning[];
    uploadErrors: SeaShenzhenBillUploadError[];
    upload: () => void;
}

mainApp.controller('SeaShenzhenBillController', ['$scope', '$http', function (
    $scope: SeaShenzhenBillScope,
    $http: ng.IHttpService
) {
    function clearResult(): void {
        $scope.message = '';
        $scope.error = '';
        $scope.warnings = [];
        $scope.uploadErrors = [];
    }

    function validate(file: File | undefined): string {
        if (!$scope.form.clearanceDateStart || !$scope.form.clearanceDateEnd) {
            return '請選擇清關日期';
        }
        if ($scope.form.clearanceDateStart > $scope.form.clearanceDateEnd) {
            return '清關日期起日不可晚於迄日';
        }
        if (!file) {
            return '請選擇檔案';
        }
        return /\.xlsx$/i.test(file.name) ? '' : '副檔名需為 xlsx';
    }

    $scope.form = { clearanceDateStart: null, clearanceDateEnd: null };
    $scope.datePopups = { start: false, end: false };
    $scope.dateOptions = {
        formatYear: 'yyyy',
        maxDate: new Date(2099, 11, 31),
        minDate: new Date(2000, 0, 1),
        startingDay: 0,
        showWeeks: false
    };
    $scope.uploading = false;
    clearResult();

    $scope.upload = function (): void {
        if ($scope.uploading) {
            return;
        }

        var fileInput = document.getElementById('seaShenzhenBillFile') as HTMLInputElement;
        var file = fileInput.files[0];
        clearResult();
        $scope.error = validate(file);
        if ($scope.error) {
            return;
        }

        var formData = new FormData();
        formData.append('file', file);
        formData.append('clearanceDateStart', moment($scope.form.clearanceDateStart).format('YYYY-MM-DD'));
        formData.append('clearanceDateEnd', moment($scope.form.clearanceDateEnd).format('YYYY-MM-DD'));

        $scope.uploading = true;
        $http.post(Router.action('SeaShenzhenBill', 'Upload'), formData, {
            transformRequest: angular.identity,
            headers: { 'Content-Type': undefined }
        }).then(function (response: ng.IHttpResponse<SeaShenzhenBillUploadResponse>): void {
            var result = response.data;
            var content = result.ReturnObject || {};
            if (result.status !== 'success' || !content.fileGuid) {
                $scope.error = result.msg || '上傳失敗';
                $scope.uploadErrors = content.Errors || [];
                return;
            }

            $scope.message = result.msg;
            $scope.warnings = content.Warnings || [];
            window.location.href = Router.action('Download', 'DownloadFile')
                + '?fileGuid=' + encodeURIComponent(content.fileGuid)
                + '&fileName=' + encodeURIComponent(content.fileName);
        }).catch(function (): void {
            $scope.error = '上傳失敗，請稍後再試';
        }).finally(function (): void {
            // 清除檔案，修正後以相同檔名重新選擇時才會讀到新的內容。
            fileInput.value = '';
            $scope.uploading = false;
        });
    };
}]);
