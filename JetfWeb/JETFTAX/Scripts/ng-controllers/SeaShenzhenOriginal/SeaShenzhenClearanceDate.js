mainApp.controller('SeaShenzhenClearanceDateController', ['$scope', '$http', function ($scope, $http) {
        var controller = 'SeaShenzhenClearanceDate';
        var criteria;
        function formatDate(date) {
            return date ? moment(date).format('YYYY-MM-DD') : null;
        }
        function buildFilters(filters) {
            return {
                DataDateStart: formatDate(filters.DataDateStart),
                DataDateEnd: formatDate(filters.DataDateEnd),
                ClearanceDateStart: formatDate(filters.ClearanceDateStart),
                ClearanceDateEnd: formatDate(filters.ClearanceDateEnd),
                HasClearanceDate: filters.HasClearanceDate
            };
        }
        function setResult(result) {
            $scope.result = result;
            $scope.pages = [];
            $scope.totalPages = result ? Math.ceil(result.TotalCount / $scope.pageSize) : 0;
            if (!result || !result.TotalCount) {
                $scope.recordsInfo = result ? '共 0 筆' : '';
                return;
            }
            // 修改日期後最後一頁可能消失，使用後端回傳的實際頁碼。
            var page = result.PageIndex;
            var total = result.TotalCount;
            var start = (page - 1) * $scope.pageSize + 1;
            var end = Math.min(page * $scope.pageSize, total);
            $scope.recordsInfo = '顯示第 ' + start + ' 至 ' + end + ' 筆，共 ' + total + ' 筆';
            var maxVisible = 10;
            var first = Math.max(1, Math.min(page - Math.floor(maxVisible / 2), $scope.totalPages - maxVisible + 1));
            var last = Math.min($scope.totalPages, first + maxVisible - 1);
            for (var i = first; i <= last; i++) {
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
        $scope.reset = function () {
            $scope.filters = { HasClearanceDate: null };
            $scope.datePopups = {};
            setResult(null);
            $scope.message = $scope.error = '';
        };
        $scope.reset();
        $scope.changeClearanceStatus = function () {
            if ($scope.filters.HasClearanceDate === false) {
                $scope.filters.ClearanceDateStart = null;
                $scope.filters.ClearanceDateEnd = null;
            }
        };
        $scope.search = function () {
            // 換頁和儲存後沿用上次送出的條件，不套用尚未查詢的變動。
            criteria = angular.copy($scope.filters);
            $scope.message = '';
            $scope.loadPage(1);
        };
        $scope.exportExcel = function () {
            if ($scope.exporting || $scope.loading || $scope.edit) {
                return;
            }
            $scope.exporting = true;
            $scope.message = $scope.error = '';
            $http.post(Router.action(controller, 'ExportExcel'), buildFilters($scope.filters)).then(function (response) {
                var result = response.data;
                var file = result.ReturnObject;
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
        $scope.changePage = function (page) {
            if (page >= 1 && page <= $scope.totalPages && page !== $scope.result.PageIndex) {
                $scope.loadPage(page);
            }
        };
        $scope.loadPage = function (page) {
            if ($scope.loading || $scope.exporting || $scope.edit) {
                return;
            }
            $scope.loading = true;
            $scope.error = '';
            var request = angular.extend(buildFilters(criteria), {
                PageIndex: page,
                PageSize: $scope.pageSize
            });
            $http.post(Router.action(controller, 'SearchData'), request).then(function (response) {
                var result = response.data;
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
        $scope.startEdit = function (row) {
            $scope.message = $scope.error = '';
            $scope.edit = {
                row: row,
                opened: false,
                date: row.ClearanceDate ? moment(row.ClearanceDate, 'YYYY-MM-DD').toDate() : null
            };
        };
        $scope.cancelEdit = function () {
            $scope.edit = null;
            $scope.error = '';
        };
        $scope.save = function () {
            if (!$scope.edit || $scope.saving) {
                return;
            }
            var row = $scope.edit.row;
            var date = formatDate($scope.edit.date);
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
            var data = $.param({
                __RequestVerificationToken: $('#clearanceSearch input[name="__RequestVerificationToken"]').val(),
                mainNumber: row.MainNumber,
                clearanceDate: date,
                version: row.Version
            });
            $http.post(Router.action(controller, 'Update'), data, {
                headers: { 'Content-Type': 'application/x-www-form-urlencoded; charset=UTF-8' }
            }).then(function (response) {
                var result = response.data;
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
