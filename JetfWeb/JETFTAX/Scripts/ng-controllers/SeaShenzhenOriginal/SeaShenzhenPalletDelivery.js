mainApp.controller('SeaShenzhenPalletDeliveryController', ['$scope', '$http', function ($scope, $http) {
        var editModalSelector = '#seaShenzhenPalletDeliveryEditModal';
        $scope.data = [];
        $scope.loading = false;
        $scope.saving = false;
        $scope.isSearched = false;
        $scope.recordsInfo = '';
        $scope.currentPage = 1;
        $scope.pageSize = '10';
        $scope.totalCount = 0;
        $scope.totalPages = 0;
        $scope.startDatePopup = { opened: false };
        $scope.endDatePopup = { opened: false };
        $scope.dateOptions = {
            formatYear: 'yyyy',
            maxDate: new Date(2099, 11, 31),
            minDate: new Date(2000, 0, 1),
            startingDay: 0,
            showWeeks: false
        };
        // 預設查詢今天輸入的資料。
        $scope.searchForm = {
            createdDateStart: new Date(),
            createdDateEnd: new Date(),
            jetfSerial: ''
        };
        $scope.editForm = createEmptyEditForm();
        $scope.openStartDatePopup = function () {
            $scope.startDatePopup.opened = true;
        };
        $scope.openEndDatePopup = function () {
            $scope.endDatePopup.opened = true;
        };
        $scope.search = function () {
            $scope.currentPage = 1;
            $scope.loadData();
        };
        $scope.clearSearch = function () {
            $scope.searchForm = {
                createdDateStart: null,
                createdDateEnd: null,
                jetfSerial: ''
            };
            $scope.data = [];
            $scope.isSearched = false;
            $scope.recordsInfo = '';
            $scope.currentPage = 1;
            $scope.totalCount = 0;
            $scope.totalPages = 0;
        };
        $scope.loadData = function () {
            if (!isValidDateRange()) {
                return;
            }
            $scope.loading = true;
            $http.post(Router.action('SeaShenzhenPalletDelivery', 'SearchData'), buildRequest($scope.currentPage, $scope.parsePageSize()))
                .then(function (response) {
                var result = response.data || {};
                if (result.error) {
                    showError('查詢失敗: ' + result.error);
                    return;
                }
                $scope.data = result.Data || [];
                $scope.totalCount = result.TotalCount || 0;
                $scope.totalPages = Math.ceil($scope.totalCount / $scope.parsePageSize()) || 0;
                $scope.isSearched = true;
                updateRecordsInfo();
            })
                .catch(function () {
                showError('查詢失敗，請稍後再試');
            })
                .finally(function () {
                $scope.loading = false;
            });
        };
        $scope.openCreateModal = function () {
            $scope.editForm = createEmptyEditForm();
            $(editModalSelector).modal('show');
        };
        $scope.openEditModal = function (item) {
            $scope.editForm = {
                id: item.Id,
                jetfSerial: item.JetfSerial,
                hctPalletFee: item.HctPalletFee,
                shenzhenAgreedPalletFee: item.ShenzhenAgreedPalletFee,
                cod: item.Cod
            };
            $(editModalSelector).modal('show');
        };
        $scope.save = function () {
            var errors = validateEditForm();
            if (errors.length > 0) {
                showError(errors.join('\n'));
                return;
            }
            var form = $scope.editForm;
            var isEdit = form.id !== null;
            var actionText = isEdit ? '修改' : '新增';
            $scope.saving = true;
            $http.post(Router.action('SeaShenzhenPalletDelivery', isEdit ? 'Update' : 'Create'), {
                Id: form.id,
                JetfSerial: form.jetfSerial.trim(),
                HctPalletFeeText: String(form.hctPalletFee),
                ShenzhenAgreedPalletFeeText: String(form.shenzhenAgreedPalletFee),
                CodText: String(form.cod)
            })
                .then(function (response) {
                var result = response.data || {};
                if (result.status !== 'success') {
                    showError(result.msg || actionText + '失敗');
                    return;
                }
                showSuccess(result.msg || actionText + '成功');
                $(editModalSelector).modal('hide');
                // 新增的資料排在最前面，回到第一頁；修改則留在目前頁面。
                if (isEdit) {
                    $scope.loadData();
                }
                else {
                    $scope.search();
                }
            })
                .catch(function () {
                showError(actionText + '失敗，請稍後再試');
            })
                .finally(function () {
                $scope.saving = false;
            });
        };
        $scope.changePageSize = function () {
            $scope.currentPage = 1;
            $scope.loadData();
        };
        $scope.changePage = function (page) {
            if (page < 1 || page > $scope.totalPages || page === $scope.currentPage) {
                return;
            }
            $scope.currentPage = page;
            $scope.loadData();
        };
        $scope.previousPage = function () {
            if ($scope.currentPage > 1) {
                $scope.currentPage--;
                $scope.loadData();
            }
        };
        $scope.nextPage = function () {
            if ($scope.currentPage < $scope.totalPages) {
                $scope.currentPage++;
                $scope.loadData();
            }
        };
        $scope.getPages = function () {
            var pages = [];
            var startPage = Math.max(1, $scope.currentPage - 2);
            var endPage = Math.min($scope.totalPages, $scope.currentPage + 2);
            for (var i = startPage; i <= endPage; i++) {
                pages.push(i);
            }
            return pages;
        };
        $scope.parsePageSize = function () {
            return parseInt($scope.pageSize, 10);
        };
        function createEmptyEditForm() {
            return {
                id: null,
                jetfSerial: '',
                hctPalletFee: null,
                shenzhenAgreedPalletFee: null,
                cod: null
            };
        }
        // type="number" 輸入非數字時 ng-model 會是 undefined，一併視為未填。
        function validateEditForm() {
            var errors = [];
            var form = $scope.editForm;
            if (!form.jetfSerial || !form.jetfSerial.trim()) {
                errors.push('派送單號必填');
            }
            validateFee(form.hctPalletFee, '新竹物流棧板費', errors);
            validateFee(form.shenzhenAgreedPalletFee, '新遞同意棧板費', errors);
            validateFee(form.cod, '新竹代收金額', errors, true);
            return errors;
        }
        /** 棧板費須為正整數，僅新竹代收金額允許輸入 0。 */
        function validateFee(value, fieldName, errors, allowZero) {
            if (allowZero === void 0) { allowZero = false; }
            if (value === null || value === undefined) {
                errors.push(fieldName + '必填');
                return;
            }
            if (Math.floor(value) !== value) {
                errors.push(fieldName + '需為整數');
                return;
            }
            if (value < 0 || (!allowZero && value === 0)) {
                errors.push(fieldName + (allowZero ? '不可小於 0' : '需大於 0'));
            }
        }
        function buildRequest(pageIndex, pageSize) {
            return {
                CreatedDateStart: formatDate($scope.searchForm.createdDateStart),
                CreatedDateEnd: formatDate($scope.searchForm.createdDateEnd),
                JetfSerial: $scope.searchForm.jetfSerial,
                PageIndex: pageIndex,
                PageSize: pageSize
            };
        }
        // 只比較日期，避免預設日期帶有時間造成同一天被判定為起大於迄。
        function isValidDateRange() {
            var startDate = formatDate($scope.searchForm.createdDateStart);
            var endDate = formatDate($scope.searchForm.createdDateEnd);
            if (startDate && endDate && startDate > endDate) {
                showError('開始日期不可大於結束日期');
                return false;
            }
            return true;
        }
        function updateRecordsInfo() {
            if ($scope.totalCount === 0) {
                $scope.recordsInfo = '共 0 筆';
                return;
            }
            var pageSize = $scope.parsePageSize();
            var start = ($scope.currentPage - 1) * pageSize + 1;
            var end = Math.min($scope.currentPage * pageSize, $scope.totalCount);
            $scope.recordsInfo = '顯示第 ' + start + ' 至 ' + end + ' 筆，共 ' + $scope.totalCount + ' 筆';
        }
        function formatDate(date) {
            if (!date) {
                return '';
            }
            var currentDate = new Date(date);
            var month = '' + (currentDate.getMonth() + 1);
            var day = '' + currentDate.getDate();
            var year = currentDate.getFullYear();
            if (month.length < 2) {
                month = '0' + month;
            }
            if (day.length < 2) {
                day = '0' + day;
            }
            return [year, month, day].join('-');
        }
        function showSuccess(message) {
            swal({
                title: '成功',
                text: message,
                icon: 'success'
            });
        }
        function showError(message) {
            swal({
                title: '錯誤',
                text: message,
                icon: 'error'
            });
        }
        $scope.loadData();
    }]);
