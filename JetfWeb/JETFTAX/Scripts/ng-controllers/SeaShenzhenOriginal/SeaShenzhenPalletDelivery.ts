interface SeaShenzhenPalletDeliveryRow {
    Id: number;
    JetfSerial: string;
    HctPalletFee: number;
    ShenzhenAgreedPalletFee: number;
    Cod: number;
    CreatedTimeText: string;
    CreatedUser: string;
    UpdatedTimeText: string | null;
    UpdatedUser: string | null;
}

interface SeaShenzhenPalletDeliveryQueryResponse {
    Data?: SeaShenzhenPalletDeliveryRow[];
    TotalCount?: number;
    error?: string;
}

interface SeaShenzhenPalletDeliverySearchForm {
    createdDateStart: Date | null;
    createdDateEnd: Date | null;
    jetfSerial: string;
}

// id 為 null 表示新增，有值表示修改該筆資料。
interface SeaShenzhenPalletDeliveryEditForm {
    id: number | null;
    jetfSerial: string;
    hctPalletFee: number | null;
    shenzhenAgreedPalletFee: number | null;
    cod: number | null;
}

interface SeaShenzhenPalletDeliveryScope extends ng.IScope {
    data: SeaShenzhenPalletDeliveryRow[];
    loading: boolean;
    saving: boolean;
    isSearched: boolean;
    recordsInfo: string;
    currentPage: number;
    pageSize: string;
    totalCount: number;
    totalPages: number;
    startDatePopup: { opened: boolean };
    endDatePopup: { opened: boolean };
    dateOptions: any;
    searchForm: SeaShenzhenPalletDeliverySearchForm;
    editForm: SeaShenzhenPalletDeliveryEditForm;
    openStartDatePopup: () => void;
    openEndDatePopup: () => void;
    search: () => void;
    clearSearch: () => void;
    loadData: () => void;
    openCreateModal: () => void;
    openEditModal: (item: SeaShenzhenPalletDeliveryRow) => void;
    save: () => void;
    changePageSize: () => void;
    changePage: (page: number) => void;
    previousPage: () => void;
    nextPage: () => void;
    getPages: () => number[];
    parsePageSize: () => number;
}

mainApp.controller('SeaShenzhenPalletDeliveryController', ['$scope', '$http', function (
    $scope: SeaShenzhenPalletDeliveryScope,
    $http: ng.IHttpService
) {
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

    $scope.openStartDatePopup = function (): void {
        $scope.startDatePopup.opened = true;
    };

    $scope.openEndDatePopup = function (): void {
        $scope.endDatePopup.opened = true;
    };

    $scope.search = function (): void {
        $scope.currentPage = 1;
        $scope.loadData();
    };

    $scope.clearSearch = function (): void {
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

    $scope.loadData = function (): void {
        if (!isValidDateRange()) {
            return;
        }

        $scope.loading = true;

        $http.post(Router.action('SeaShenzhenPalletDelivery', 'SearchData'), buildRequest($scope.currentPage, $scope.parsePageSize()))
            .then(function (response: ng.IHttpResponse<SeaShenzhenPalletDeliveryQueryResponse>): void {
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
            .catch(function (): void {
                showError('查詢失敗，請稍後再試');
            })
            .finally(function (): void {
                $scope.loading = false;
            });
    };

    $scope.openCreateModal = function (): void {
        $scope.editForm = createEmptyEditForm();
        $(editModalSelector).modal('show');
    };

    $scope.openEditModal = function (item: SeaShenzhenPalletDeliveryRow): void {
        $scope.editForm = {
            id: item.Id,
            jetfSerial: item.JetfSerial,
            hctPalletFee: item.HctPalletFee,
            shenzhenAgreedPalletFee: item.ShenzhenAgreedPalletFee,
            cod: item.Cod
        };
        $(editModalSelector).modal('show');
    };

    $scope.save = function (): void {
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
            .then(function (response: ng.IHttpResponse<ApiResponse>): void {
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
                } else {
                    $scope.search();
                }
            })
            .catch(function (): void {
                showError(actionText + '失敗，請稍後再試');
            })
            .finally(function (): void {
                $scope.saving = false;
            });
    };

    $scope.changePageSize = function (): void {
        $scope.currentPage = 1;
        $scope.loadData();
    };

    $scope.changePage = function (page: number): void {
        if (page < 1 || page > $scope.totalPages || page === $scope.currentPage) {
            return;
        }

        $scope.currentPage = page;
        $scope.loadData();
    };

    $scope.previousPage = function (): void {
        if ($scope.currentPage > 1) {
            $scope.currentPage--;
            $scope.loadData();
        }
    };

    $scope.nextPage = function (): void {
        if ($scope.currentPage < $scope.totalPages) {
            $scope.currentPage++;
            $scope.loadData();
        }
    };

    $scope.getPages = function (): number[] {
        var pages: number[] = [];
        var startPage = Math.max(1, $scope.currentPage - 2);
        var endPage = Math.min($scope.totalPages, $scope.currentPage + 2);

        for (var i = startPage; i <= endPage; i++) {
            pages.push(i);
        }

        return pages;
    };

    $scope.parsePageSize = function (): number {
        return parseInt($scope.pageSize, 10);
    };

    function createEmptyEditForm(): SeaShenzhenPalletDeliveryEditForm {
        return {
            id: null,
            jetfSerial: '',
            hctPalletFee: null,
            shenzhenAgreedPalletFee: null,
            cod: null
        };
    }

    // type="number" 輸入非數字時 ng-model 會是 undefined，一併視為未填。
    function validateEditForm(): string[] {
        var errors: string[] = [];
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
    function validateFee(value: number | null, fieldName: string, errors: string[], allowZero = false): void {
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

    function buildRequest(pageIndex: number, pageSize: number): any {
        return {
            CreatedDateStart: formatDate($scope.searchForm.createdDateStart),
            CreatedDateEnd: formatDate($scope.searchForm.createdDateEnd),
            JetfSerial: $scope.searchForm.jetfSerial,
            PageIndex: pageIndex,
            PageSize: pageSize
        };
    }

    // 只比較日期，避免預設日期帶有時間造成同一天被判定為起大於迄。
    function isValidDateRange(): boolean {
        var startDate = formatDate($scope.searchForm.createdDateStart);
        var endDate = formatDate($scope.searchForm.createdDateEnd);
        if (startDate && endDate && startDate > endDate) {
            showError('開始日期不可大於結束日期');
            return false;
        }

        return true;
    }

    function updateRecordsInfo(): void {
        if ($scope.totalCount === 0) {
            $scope.recordsInfo = '共 0 筆';
            return;
        }

        var pageSize = $scope.parsePageSize();
        var start = ($scope.currentPage - 1) * pageSize + 1;
        var end = Math.min($scope.currentPage * pageSize, $scope.totalCount);
        $scope.recordsInfo = '顯示第 ' + start + ' 至 ' + end + ' 筆，共 ' + $scope.totalCount + ' 筆';
    }

    function formatDate(date: Date | null): string {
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

    function showSuccess(message: string): void {
        swal({
            title: '成功',
            text: message,
            icon: 'success'
        });
    }

    function showError(message: string): void {
        swal({
            title: '錯誤',
            text: message,
            icon: 'error'
        });
    }

    $scope.loadData();
}]);
