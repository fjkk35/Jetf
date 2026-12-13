interface SeaShenzhenCodAdjustmentRow {
    Id: number;
    DataDateText: string;
    DataTypeDisplay: string;
    TrackingNo: string;
    JetfSerial: string;
    Cc: number | null;
    Version: string;
}

interface SeaShenzhenCodAdjustmentScope extends ng.IScope {
    jetfSerial: string;
    item: SeaShenzhenCodAdjustmentRow;
    ccText: string;
    loading: boolean;
    saving: boolean;
    submitted: boolean;
    success: boolean;
    message: string;
    error: string;
    search: () => void;
    save: () => void;
}

mainApp.controller('SeaShenzhenCodAdjustmentController', ['$scope', '$http', function (
    $scope: SeaShenzhenCodAdjustmentScope, $http: ng.IHttpService
) {
    const controller = 'SeaShenzhenCodAdjustment';
    const modal = $('#codAdjustmentModal');
    // 等彈窗顯示完成再選取原金額，方便直接輸入新的代收金額。
    modal.on('shown.bs.modal', function () {
        $('#codAmount').focus().select();
    });

    /** 依完整託運單號查詢原檔，保留資料版本並將目前的代收金額帶入修改彈窗。 */
    $scope.search = function (): void {
        if ($scope.loading || $scope.saving) {
            return;
        }

        const serial = ($scope.jetfSerial || '').trim();
        $scope.success = false;
        $scope.message = '';
        if (!serial) {
            $scope.message = '請輸入託運單號';
            return;
        }

        $scope.loading = true;
        $http.post<ApiResponse<SeaShenzhenCodAdjustmentRow>>(Router.action(controller, 'SearchData'), { JetfSerial: serial })
            .then(function (response) {
                const result = response.data;
                if (result.status !== 'success' || !result.ReturnObject) {
                    $scope.message = result.msg || '無法查詢託運資料';
                    return;
                }

                $scope.item = result.ReturnObject;
                $scope.ccText = $scope.item.Cc === null ? '' : String($scope.item.Cc);
                $scope.error = '';
                $scope.submitted = false;
                modal.modal('show');
            })
            .catch(function () {
                $scope.message = '查詢失敗，請稍後再試';
            })
            .finally(function () {
                $scope.loading = false;
            });
    };

    /** 驗證新代收金額後連同查詢時的版本送出，待後端確認物流受理且原檔已更新才關閉彈窗。 */
    $scope.save = function (): void {
        if (!$scope.item || $scope.saving || $scope.submitted) {
            return;
        }

        const amount = ($scope.ccText || '').trim();
        if (!/^\d+$/.test(amount) || Number(amount) > 2147483647) {
            $scope.error = '代收金額須為 0 或正整數，且不可超過 2147483647 元';
            return;
        }
        if (Number(amount) === $scope.item.Cc) {
            $scope.error = '代收金額未變更';
            return;
        }

        $scope.error = '';
        $scope.saving = true;
        const data = $.param({
            __RequestVerificationToken: modal.find('input[name="__RequestVerificationToken"]').val(),
            Id: $scope.item.Id,
            JetfSerial: $scope.item.JetfSerial,
            Version: $scope.item.Version,
            CcText: amount
        });
        $http.post<ApiResponse>(Router.action(controller, 'Update'), data, {
            headers: { 'Content-Type': 'application/x-www-form-urlencoded; charset=UTF-8' }
        })
            .then(function (response) {
                const result = response.data;
                if (result.status !== 'success') {
                    $scope.error = result.msg || '無法確認調整結果，請先核對傳送紀錄';
                    return;
                }

                modal.modal('hide');
                $scope.success = true;
                $scope.message = '託運單號 ' + $scope.item.JetfSerial + ' 已傳送新竹物流，代收金額已更新為 ' + Number(amount) + ' 元。';
            })
            .catch(function () {
                $scope.error = '無法確認調整結果，請先核對傳送紀錄及託運資料';
            })
            .finally(function () {
                // 回應不明時可能已由物流端受理，關閉後重新查詢才可再次傳送。
                $scope.submitted = true;
                $scope.saving = false;
            });
    };
}]);
