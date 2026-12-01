/// <reference path="../../types/global.d.ts" />

interface FlightArrivalUploadScope extends ng.IScope {
    uploading: boolean;
    /** 檢查所選檔案並送出匯入請求。 */
    upload: () => void;
}

/**
 * 初始化檔案上傳狀態與送出流程。
 * @param $scope 上傳頁面的狀態與操作。
 * @param $http 傳送匯入請求的 HTTP 服務。
 */
mainApp.controller('FlightArrivalUploadController', ['$scope', '$http', function (
    $scope: FlightArrivalUploadScope,
    $http: ng.IHttpService
) {
    $scope.uploading = false;

    /**
     * 檢查 xlsx 檔案、避免重複送出，並在請求結束後清除所選檔案與上傳狀態。
     * @returns 無回傳值。
     */
    $scope.upload = function (): void {
        if ($scope.uploading) {
            return;
        }

        var fileInput = document.getElementById('fileTax') as HTMLInputElement;
        var file = fileInput && fileInput.files && fileInput.files.length > 0
            ? fileInput.files[0]
            : null;

        if (!file || file.size === 0) {
            swal({ title: '未選擇檔案', icon: 'error' });
            return;
        }

        if (!/\.xlsx$/i.test(file.name)) {
            swal({ title: '副檔名需為xlsx', icon: 'error' });
            return;
        }

        var formData = new FormData();
        formData.append('file', file);
        $scope.uploading = true;

        $http.post(Router.action('FlightArrivalUpload', 'UploadFile'), formData, {
            transformRequest: angular.identity,
            headers: { 'Content-Type': undefined }
        }).then(function (response: ng.IHttpResponse<ApiResponse>): void {
            var data = response.data || {};

            swal({
                title: data.msg || '上傳失敗，請稍後再試',
                icon: data.status === 'success' ? 'success' : 'error'
            });
        }).catch(function (): void {
            swal({ title: '上傳失敗，請稍後再試', icon: 'error' });
        }).finally(function (): void {
            // 無論請求成功或失敗，都恢復可上傳狀態並清空檔案。
            $scope.uploading = false;
            fileInput.value = '';
        });
    };
}]);
