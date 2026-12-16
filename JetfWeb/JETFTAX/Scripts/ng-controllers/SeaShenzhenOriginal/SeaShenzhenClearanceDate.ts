interface SeaShenzhenClearanceDateFilters {
    DataDateStart?: Date;
    DataDateEnd?: Date;
    ClearanceDateStart?: Date;
    ClearanceDateEnd?: Date;
    HasClearanceDate: boolean | null;
}

interface SeaShenzhenClearanceDateRow {
    DataDate: string;
    DataTypeDisplay: string;
    MainNumber: string;
    ClearanceDate: string | null;
    Version: string;
}

interface SeaShenzhenClearanceDatePage {
    Data: SeaShenzhenClearanceDateRow[];
    TotalCount: number;
    PageIndex: number;
}

interface SeaShenzhenClearanceDateScope extends ng.IScope {
    filters: SeaShenzhenClearanceDateFilters;
    dateOptions: { formatYear: string; minDate: Date; maxDate: Date; startingDay: number; showWeeks: boolean };
    datePopups: { [field: string]: boolean };
    result: SeaShenzhenClearanceDatePage;
    pageSize: number;
    totalPages: number;
    pages: number[];
    recordsInfo: string;
    loading: boolean;
    exporting: boolean;
    saving: boolean;
    error: string;
    message: string;
    edit: { row: SeaShenzhenClearanceDateRow; date: Date | null; opened: boolean };
    reset: () => void;
    changeClearanceStatus: () => void;
    search: () => void;
    exportExcel: () => void;
    loadPage: (page: number) => void;
    changePage: (page: number) => void;
    startEdit: (row: SeaShenzhenClearanceDateRow) => void;
    cancelEdit: () => void;
    save: () => void;
}

mainApp.controller('SeaShenzhenClearanceDateController', ['$scope', '$http', function (
    $scope: SeaShenzhenClearanceDateScope, $http: ng.IHttpService
) {
    const controller = 'SeaShenzhenClearanceDate';
    let criteria: SeaShenzhenClearanceDateFilters;

    function formatDate(date: Date): string | null {
        return date ? moment(date).format('YYYY-MM-DD') : null;
    }

    function buildFilters(filters: SeaShenzhenClearanceDateFilters) {
        return {
            DataDateStart: formatDate(filters.DataDateStart),
            DataDateEnd: formatDate(filters.DataDateEnd),
            ClearanceDateStart: formatDate(filters.ClearanceDateStart),
            ClearanceDateEnd: formatDate(filters.ClearanceDateEnd),
            HasClearanceDate: filters.HasClearanceDate
        };
    }

    function setResult(result: SeaShenzhenClearanceDatePage | null): void {
        $scope.result = result;
        $scope.pages = [];
        $scope.totalPages = result ? Math.ceil(result.TotalCount / $scope.pageSize) : 0;
        if (!result || !result.TotalCount) {
            $scope.recordsInfo = result ? '共 0 筆' : '';
            return;
        }

        // 修改日期後最後一頁可能消失，使用後端回傳的實際頁碼。
        const page = result.PageIndex;
        const total = result.TotalCount;
        const start = (page - 1) * $scope.pageSize + 1;
        const end = Math.min(page * $scope.pageSize, total);
        $scope.recordsInfo = '顯示第 ' + start + ' 至 ' + end + ' 筆，共 ' + total + ' 筆';
        const maxVisible = 10;
        const first = Math.max(1, Math.min(page - Math.floor(maxVisible / 2), $scope.totalPages - maxVisible + 1));
        const last = Math.min($scope.totalPages, first + maxVisible - 1);
        for (let i = first; i <= last; i++) {
            $scope.pages.push(i);
        }
    }

    $scope.dateOptions = {
        formatYear: 'yyyy',
        maxDate: new Date(2099, 11, 31),
        minDate: new Date(2000, 0, 1),
        startingDay: 0,
        showWeeks: false
    };
    $scope.pageSize = 10;
    $scope.reset = function (): void {
        $scope.filters = { HasClearanceDate: null };
        $scope.datePopups = {};
        setResult(null);
        $scope.message = $scope.error = '';
    };
    $scope.reset();

    $scope.changeClearanceStatus = function (): void {
        if ($scope.filters.HasClearanceDate === false) {
            $scope.filters.ClearanceDateStart = null;
            $scope.filters.ClearanceDateEnd = null;
        }
    };

    $scope.search = function (): void {
        // 換頁和儲存後沿用上次送出的條件，不套用尚未查詢的變動。
        criteria = angular.copy($scope.filters);
        $scope.message = '';
        $scope.loadPage(1);
    };

    $scope.exportExcel = function (): void {
        if ($scope.exporting || $scope.loading || $scope.edit) {
            return;
        }

        $scope.exporting = true;
        $scope.message = $scope.error = '';
        $http.post<ApiResponse<{ fileGuid: string; fileName: string }>>(
            Router.action(controller, 'ExportExcel'), buildFilters($scope.filters)
        ).then(function (response) {
            const result = response.data;
            const file = result.ReturnObject;
            if (result.status !== 'success' || !file || !file.fileGuid || !file.fileName) {
                $scope.error = result.msg || '清關日期匯出失敗';
                return;
            }

            window.location.href = Router.action('Download', 'DownloadFile')
                + '?fileGuid=' + encodeURIComponent(file.fileGuid)
                + '&fileName=' + encodeURIComponent(file.fileName);
        }).catch(function () {
            $scope.error = '清關日期匯出失敗，請稍後再試';
        }).finally(function () {
            $scope.exporting = false;
        });
    };

    $scope.changePage = function (page: number): void {
        if (page >= 1 && page <= $scope.totalPages && page !== $scope.result.PageIndex) {
            $scope.loadPage(page);
        }
    };

    $scope.loadPage = function (page: number): void {
        if ($scope.loading || $scope.exporting || $scope.edit) {
            return;
        }

        $scope.loading = true;
        $scope.error = '';
        const request = angular.extend(buildFilters(criteria), {
            PageIndex: page,
            PageSize: $scope.pageSize
        });
        $http.post<ApiResponse<SeaShenzhenClearanceDatePage>>(Router.action(controller, 'SearchData'), request).then(function (response) {
            const result = response.data;
            if (result.status !== 'success' || !result.ReturnObject) {
                setResult(null);
                $scope.error = result.msg || '清關日期查詢失敗';
                return;
            }

            setResult(result.ReturnObject);
        }).catch(function () {
            setResult(null);
            $scope.error = '清關日期查詢失敗，請稍後再試';
        }).finally(function () {
            $scope.loading = false;
        });
    };

    $scope.startEdit = function (row): void {
        $scope.message = $scope.error = '';
        $scope.edit = {
            row: row,
            opened: false,
            date: row.ClearanceDate ? moment(row.ClearanceDate, 'YYYY-MM-DD').toDate() : null
        };
    };

    $scope.cancelEdit = function (): void {
        $scope.edit = null;
        $scope.error = '';
    };

    $scope.save = function (): void {
        if (!$scope.edit || $scope.saving) {
            return;
        }

        const row = $scope.edit.row;
        const date = formatDate($scope.edit.date);
        if (!date) {
            $scope.error = '清關日期不可空白';
            return;
        }
        if ($scope.edit.date < $scope.dateOptions.minDate || $scope.edit.date > $scope.dateOptions.maxDate) {
            $scope.error = '清關日期須在 2000-01-01 至 2099-12-31 之間';
            return;
        }
        if (date === row.ClearanceDate) {
            $scope.cancelEdit();
            return;
        }

        $scope.error = '';
        $scope.saving = true;
        const data = $.param({
            __RequestVerificationToken: $('#clearanceSearch input[name="__RequestVerificationToken"]').val(),
            mainNumber: row.MainNumber,
            clearanceDate: date,
            version: row.Version
        });
        $http.post<ApiResponse>(Router.action(controller, 'Update'), data, {
            headers: { 'Content-Type': 'application/x-www-form-urlencoded; charset=UTF-8' }
        }).then(function (response) {
            const result = response.data;
            if (result.status !== 'success') {
                $scope.error = result.msg || '無法確認儲存結果，請重新查詢';
                return;
            }

            $scope.message = '主號 ' + row.MainNumber + ' 的清關日期已更新為 ' + date;
            $scope.edit = null;
            $scope.loadPage($scope.result.PageIndex);
        }).catch(function () {
            $scope.error = '無法確認儲存結果，請重新查詢';
        }).finally(function () {
            $scope.saving = false;
        });
    };
}]);
